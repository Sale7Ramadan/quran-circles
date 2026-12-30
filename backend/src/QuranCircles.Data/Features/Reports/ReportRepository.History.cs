using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Reports.Models;

namespace QuranCircles.Data.Features.Reports;

internal sealed partial class ReportRepository
{
    private async Task HistoryAsync(ReportQuery f, IQueryable<EducationContextData> contexts, ReportData data, CancellationToken ct)
    {
        // Normalize UTC timestamps to the same calendar as the attendance session before paging.
        var recitationRecords = from r in db.RecitationRecords
            join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = r.CircleTeacherId }
                equals new { c.EnrollmentId, c.AssignmentId }
            where r.DeletedAt == null && r.RecitationAt >= f.FromUtc && r.RecitationAt < f.UntilUtc
            select new
            {
                r.Id, Day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(r.RecitationAt, f.ZoneId)),
                c.CircleName, c.TeacherName, Kind = 1, Title = (string?)null,
                First = (int?)r.FromPage, Last = (int?)r.ToPage,
                Status = (short?)null, Due = (DateOnly?)null
            };
        var revisionRecords = from r in db.RevisionRecords
            join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = r.CircleTeacherId }
                equals new { c.EnrollmentId, c.AssignmentId }
            where r.DeletedAt == null && r.RevisionAt >= f.FromUtc && r.RevisionAt < f.UntilUtc
            select new
            {
                r.Id, Day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(r.RevisionAt, f.ZoneId)),
                c.CircleName, c.TeacherName, Kind = 2, Title = (string?)null,
                First = (int?)r.FromPage, Last = (int?)r.ToPage,
                Status = (short?)null, Due = (DateOnly?)null
            };
        var homeworkRecords = from r in db.HomeworkRecords
            join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = r.CircleTeacherId }
                equals new { c.EnrollmentId, c.AssignmentId }
            where r.DeletedAt == null && r.CreatedAt >= f.FromUtc && r.CreatedAt < f.UntilUtc
            select new
            {
                r.Id, Day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(r.CreatedAt, f.ZoneId)),
                c.CircleName, c.TeacherName, Kind = 3, Title = (string?)null,
                First = (int?)r.FromPage, Last = (int?)r.ToPage,
                Status = (short?)null, Due = r.DueDate
            };
        var examinations = from r in db.Examinations
            join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = r.CircleTeacherId }
                equals new { c.EnrollmentId, c.AssignmentId }
            where r.DeletedAt == null && r.ExaminationAt >= f.FromUtc && r.ExaminationAt < f.UntilUtc
            select new
            {
                r.Id, Day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(r.ExaminationAt, f.ZoneId)),
                c.CircleName, c.TeacherName, Kind = 4, Title = r.Title,
                First = (int?)null, Last = (int?)null,
                Status = (short?)r.Result, Due = (DateOnly?)null
            };
        var attendanceRecords = from r in db.AttendanceRecords
            join s in db.CircleSessions on r.CircleSessionId equals s.Id
            join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = s.CircleTeacherId }
                equals new { c.EnrollmentId, c.AssignmentId }
            where r.DeletedAt == null && s.SessionDate >= f.From && s.SessionDate < f.Until
            select new
            {
                r.Id, Day = s.SessionDate,
                c.CircleName, c.TeacherName, Kind = 5, Title = (string?)null,
                First = (int?)null, Last = (int?)null,
                Status = (short?)r.Status, Due = (DateOnly?)null
            };
        var events = recitationRecords.Concat(revisionRecords).Concat(homeworkRecords)
            .Concat(examinations).Concat(attendanceRecords);
        data.HistoryCount = await events.CountAsync(ct);
        if (f.Export && data.HistoryCount > f.Limit) return;
        data.History = await events.OrderByDescending(x => x.Day).ThenBy(x => x.Kind).ThenBy(x => x.Id)
            .Skip(f.Offset).Take(f.Limit)
            .Select(x => new StudentEvent(x.Id, x.Day, x.CircleName, x.TeacherName, x.Kind,
                x.Title, x.First, x.Last, x.Status, x.Due)).ToListAsync(ct);
    }
}
