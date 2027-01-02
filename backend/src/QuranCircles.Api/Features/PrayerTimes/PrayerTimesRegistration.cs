using QuranCircles.BS.Features.PrayerTimes;
using QuranCircles.Data.Features.PrayerTimes;

namespace QuranCircles.Api.Features.PrayerTimes;

internal static class PrayerTimesRegistration
{
    public static void AddPrayerTimes(this WebApplicationBuilder builder)
    {
        var options = builder.Configuration.GetSection("PrayerTimes").Get<PrayerTimesOptions>() ?? new();
        if (options.Enabled && (PrayerGovernorate.Find(options.DefaultGovernorate) is null
            || options.Method is < 0 or > 23 || options.School is < 0 or > 1))
            throw new InvalidOperationException("Invalid PrayerTimes settings.");

        builder.Services.AddSingleton(options)
            .AddSingleton<PrayerTimesStore>()
            .AddSingleton<PrayerTimesService>();
        builder.Services.AddHttpClient(PrayerTimesService.Provider, client =>
        {
            client.BaseAddress = new Uri("https://api.aladhan.com/");
            client.Timeout = TimeSpan.FromSeconds(8);
        });
    }
}
