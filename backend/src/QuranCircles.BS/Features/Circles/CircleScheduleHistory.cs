using QuranCircles.BS.Features.Attendance;
using QuranCircles.Data.Features.Circles;

namespace QuranCircles.BS.Features.Circles;

// Pass the complete history of one authorized circle, including closed rows.
public sealed class CircleScheduleHistory(Circle circle, IReadOnlyList<CircleSchedule> schedules,
    IReadOnlyList<CircleSuspensionPeriod> suspensions, AttendanceTime time)
{
    // A new circle always starts paused. At migration a paused circle gets a period,
    // and an active one already has at least one scheduled weekday.
    public DateTime? KnownFromUtc { get; } = schedules.Where(s => s.CircleId == circle.Id)
        .Select(s => (DateTime?)s.ValidFrom)
        .Concat(suspensions.Where(p => p.CircleId == circle.Id).Select(p => (DateTime?)p.StartedAt))
        .Min();

    public static bool IsSuspendedAt(CircleSuspensionPeriod period, DateTime sessionStart) =>
        period.StartedAt <= sessionStart &&
        (period.EndedAt == null || sessionStart < period.EndedAt);

    // One attendance session per local date. Null means the day predates reliable history.
    public bool? IsExpectedOn(DateOnly date, DateTime asOfUtc)
    {
        if (date > time.LocalDate(asOfUtc) || date < time.LocalDate(circle.CreatedAt)) return false;
        if (KnownFromUtc == null || date < time.LocalDate(KnownFromUtc.Value)) return null;
        var day = (short)(((int)date.DayOfWeek + 1) % 7);
        foreach (var schedule in schedules)
        {
            if (schedule.CircleId != circle.Id || schedule.DayOfWeek != day) continue;
            var start = time.Instant(date, schedule.StartTime);
            if (start > asOfUtc || start < schedule.ValidFrom || start >= schedule.ValidTo) continue;
            if (!suspensions.Any(p => p.CircleId == circle.Id && IsSuspendedAt(p, start))) return true;
        }
        if (circle.CreatedAt < KnownFromUtc && time.Instant(date, TimeOnly.MinValue) < KnownFromUtc) return null;
        return false;
    }
}
