using System.Globalization;
using System.Text.RegularExpressions;

namespace QuranCircles.BS.Features.Education;

public static class EducationTime
{
    private static readonly Regex Instant = new(
        @"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?(?:Z|[+-]\d{2}:\d{2})$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    public static DateTime Microseconds(DateTime utc) =>
        new(utc.Ticks - utc.Ticks % 10, DateTimeKind.Utc);

    public static bool TryParseInstant(string? value, out DateTime utc)
    {
        utc = default;
        if (value == null || value.Length > 40 || !Instant.IsMatch(value) ||
            !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var instant))
            return false;
        utc = Microseconds(instant.UtcDateTime);
        return true;
    }
}
