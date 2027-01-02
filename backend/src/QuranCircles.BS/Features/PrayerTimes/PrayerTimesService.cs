using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using QuranCircles.Data.Features.PrayerTimes;

namespace QuranCircles.BS.Features.PrayerTimes;

public sealed class PrayerTimesService(
    IHttpClientFactory http, PrayerTimesOptions options, PrayerTimesStore store,
    TimeProvider clock, ILogger<PrayerTimesService> logger) : IDisposable
{
    public const string Provider = "AlAdhan";
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(PrayerTimesOptions.Zone);
    private sealed class RegionCache
    {
        public SemaphoreSlim Gate { get; } = new(1);
        public PrayerTimesSnapshot? Snapshot { get; set; }
        public DateTimeOffset RetryAfter { get; set; }
    }

    private readonly Dictionary<string, RegionCache> caches =
        PrayerGovernorate.All.ToDictionary(region => region.Code, _ => new RegionCache());

    public PrayerGovernorate DefaultGovernorate => PrayerGovernorate.Find(options.DefaultGovernorate)!;

    public async Task<DailyPrayerTimes?> TodayAsync(PrayerGovernorate region, CancellationToken ct)
    {
        if (!options.Enabled) return null;
        var cache = caches[region.Code];
        var calculation = FormattableString.Invariant(
            $"{region.Latitude:R}/{region.Longitude:R}/{options.Method}/{options.School}");
        await cache.Gate.WaitAsync(ct);
        try
        {
            var now = clock.GetUtcNow();
            var date = LocalDate(now);
            cache.Snapshot ??= await store.ReadAsync(region.Code, ct);
            if (cache.Snapshot?.Times is { } saved && cache.Snapshot.Calculation == calculation
                && saved.Date == date && saved.City == region.Name
                && saved.TimeZone == PrayerTimesOptions.Zone && saved.HasOrderedTimes)
                return saved;
            if (now < cache.RetryAfter) return null;

            var times = await FetchAsync(region, date, ct);
            if (times.Date != LocalDate(clock.GetUtcNow())) return null;

            var current = new PrayerTimesSnapshot(calculation, times);
            await store.WriteAsync(region.Code, current, ct);
            cache.Snapshot = current;
            return times;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidDataException
            or IOException or UnauthorizedAccessException
            || ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            cache.RetryAfter = clock.GetUtcNow().AddMinutes(2);
            logger.LogWarning(ex, "The daily prayer schedule could not be refreshed.");
            return null;
        }
        finally { cache.Gate.Release(); }
    }

    private async Task<DailyPrayerTimes> FetchAsync(PrayerGovernorate region, DateOnly date, CancellationToken ct)
    {
        using var client = http.CreateClient(Provider);
        var zone = Uri.EscapeDataString(PrayerTimesOptions.Zone);
        var route = FormattableString.Invariant($"v1/timings/{date:dd-MM-yyyy}?latitude={region.Latitude:R}&longitude={region.Longitude:R}&method={options.Method}&school={options.School}&timezonestring={zone}");
        var result = await client.GetFromJsonAsync<ProviderResponse>(route, ct);
        if (result is not { Code: 200, Data: { } data }
            || data.Meta?.Timezone != PrayerTimesOptions.Zone
            || data.Meta.Method?.Id != options.Method
            || data.Date?.Gregorian?.Date != date.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture)
            || data.Timings is not { } timings)
            throw new InvalidDataException("Invalid date, time zone or calculation in provider schedule.");

        var times = new DailyPrayerTimes(region.Name, date, PrayerTimesOptions.Zone,
            Parse(timings.Fajr), Parse(timings.Sunrise), Parse(timings.Dhuhr),
            Parse(timings.Asr), Parse(timings.Maghrib), Parse(timings.Isha));
        return times.HasOrderedTimes
            ? times
            : throw new InvalidDataException("Provider prayer times are out of order.");
    }

    private static DateOnly LocalDate(DateTimeOffset now) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Zone).DateTime);

    private static TimeOnly Parse(string? value) =>
        TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? time
            : throw new InvalidDataException("Invalid prayer time.");

    public void Dispose()
    {
        foreach (var cache in caches.Values) cache.Gate.Dispose();
    }

    private sealed record ProviderResponse(int Code, ProviderDay? Data);
    private sealed record ProviderDay(ProviderDate? Date, ProviderMeta? Meta, ProviderTimes? Timings);
    private sealed record ProviderDate(GregorianDate? Gregorian);
    private sealed record GregorianDate(string Date);
    private sealed record ProviderMeta(string Timezone, CalculationMethod? Method);
    private sealed record CalculationMethod(int Id);
    private sealed record ProviderTimes(string Fajr, string Sunrise, string Dhuhr, string Asr, string Maghrib, string Isha);
}
