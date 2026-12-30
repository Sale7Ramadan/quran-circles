using System.Globalization;
using Microsoft.Extensions.Configuration;
using QuranCircles.BS.Features.Education;

namespace QuranCircles.BS.Features.Attendance;

public sealed class AttendanceTime(TimeProvider clock, IConfiguration configuration)
{
    public string ZoneId { get; } = configuration["Attendance:TimeZoneId"] ?? "Asia/Damascus";
    private TimeZoneInfo Zone => TimeZoneInfo.FindSystemTimeZoneById(ZoneId);
    public DateOnly Today => LocalDate(clock.GetUtcNow().UtcDateTime);
    public DateOnly LocalDate(DateTime utc) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, Zone));
    public DateOnly Date(string? value)
    {
        if (!DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new EducationException(EducationError.InvalidInput, "استخدم تاريخاً بصيغة YYYY-MM-DD.");
        return date;
    }
    public DateTime Instant(DateOnly date, TimeOnly time)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        if (Zone.IsInvalidTime(local) || Zone.IsAmbiguousTime(local))
            throw new EducationException(EducationError.InvalidInput, "وقت الجلسة المحلي غير محدد بإزاحة زمنية وحيدة.");
        return TimeZoneInfo.ConvertTimeToUtc(local, Zone);
    }
}
