using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Attendance;
using QuranCircles.BS.Features.Circles;
using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.TeacherAttendance;

namespace QuranCircles.BS.Features.TeacherAttendance;

public sealed class TeacherAttendanceReports(ITeacherAttendanceRepository repository, EducationAccess access, AttendanceTime time)
{
    public async Task<TeacherAttendanceReport> ReadAsync(Guid mosqueId, string? period, string? anchor, Guid? teacherId,
        int page, int pageSize, CancellationToken ct)
    {
        var actor = access.Reader(Roles.SuperAdmin, "MosqueAdmin");
        var now = access.Now;
        var today = time.LocalDate(now);
        var day = anchor is null ? today : time.Date(anchor);
        if (day > today || day.Year < 1900 || teacherId == Guid.Empty || page < 1 ||
            pageSize is < 1 or > 100 || (long)page * pageSize > int.MaxValue)
            throw new EducationException(EducationError.InvalidInput);

        var (first, until) = Period(day, today, period);
        var input = new TeacherAttendanceScope(mosqueId, teacherId, first, until,
            time.Instant(first, TimeOnly.MinValue), time.Instant(until, TimeOnly.MinValue));
        var data = await repository.ReportAsync(actor, input, ct) ?? throw new EducationException(EducationError.Missing);
        var assignments = data.Assignments.ToDictionary(x => x.Id);
        var byCircle = data.Assignments.ToLookup(x => x.CircleId);
        var suspensions = data.Suspensions.ToLookup(x => x.CircleId);
        var schedules = data.Schedules.ToLookup(x => x.DayOfWeek);
        var submitted = data.Submissions.ToLookup(x => (x.CircleId, x.Date));
        var rows = new List<TeacherAttendanceRow>();
        foreach (var entry in data.Submissions)
        {
            if (assignments.TryGetValue(entry.CircleTeacherId, out var teacher))
                rows.Add(new(entry.Date, teacher.TeacherName, teacher.CircleName, entry.LessonTopic, entry.SubmittedAt));
        }

        for (var date = first; date < until; date = date.AddDays(1))
        {
            var weekday = (short)(((int)date.DayOfWeek + 1) % 7);
            var checkedCircles = new HashSet<Guid>();
            foreach (var schedule in schedules[weekday])
            {
                var startsAt = time.Instant(date, schedule.StartTime);
                if (startsAt > now || schedule.ValidFrom > startsAt || schedule.ValidTo <= startsAt ||
                    submitted.Contains((schedule.CircleId, date)) ||
                    suspensions[schedule.CircleId].Any(p => CircleScheduleHistory.IsSuspendedAt(p, startsAt)))
                    continue;

                var teacher = byCircle[schedule.CircleId].SingleOrDefault(a => a.From <= startsAt &&
                    (a.Until == null || a.Until > startsAt));
                if (teacher != null && checkedCircles.Add(schedule.CircleId))
                    rows.Add(new(date, teacher.TeacherName, teacher.CircleName, null, null));
            }
        }

        var count = rows.Count(row => row.SubmittedAt.HasValue);
        var items = rows.OrderByDescending(row => row.Date).ThenBy(row => row.TeacherName, StringComparer.Ordinal)
            .ThenBy(row => row.CircleName, StringComparer.Ordinal).Skip((page - 1) * pageSize).Take(pageSize).ToArray();
        return new(first, until.AddDays(-1), count, rows.Count - count, rows.Count, items);
    }

    private static (DateOnly First, DateOnly Until) Period(DateOnly day, DateOnly today, string? period)
    {
        var weekStart = day.AddDays(-(((int)day.DayOfWeek + 1) % 7));
        var monthStart = new DateOnly(day.Year, day.Month, 1);
        var (first, until) = period switch
        {
            null or "day" => (day, day.AddDays(1)),
            "week" => (weekStart, weekStart.AddDays(7)),
            "month" => (monthStart, monthStart.AddMonths(1)),
            _ => throw new EducationException(EducationError.InvalidInput)
        };
        return (first, until > today ? today.AddDays(1) : until);
    }
}
