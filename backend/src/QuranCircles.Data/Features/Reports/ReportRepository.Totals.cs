using QuranCircles.Data.Features.Attendance;
using QuranCircles.Data.Features.Examinations;
using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Reports.Models;

namespace QuranCircles.Data.Features.Reports;

internal sealed partial class ReportRepository
{
    private async Task TotalsAsync(ReportQuery f, IQueryable<EducationContextData> contexts, ReportData data, CancellationToken ct)
    {
        // Joining multiple kinds of records before grouping would multiply the counts.
        var ids = data.Rows.Select(x => x.Id).ToArray();
        contexts = f.Group switch
        {
            Breakdown.Circle => contexts.Where(c => ids.Contains(c.CircleId)),
            Breakdown.Teacher => contexts.Where(c => ids.Contains(c.TeacherId)),
            _ => contexts.Where(c => ids.Contains(c.StudentId))
        };
        if (f.Type is "students" or "teachers" or "attendance")
        {
            var attendance = from r in db.AttendanceRecords
                join s in db.CircleSessions on r.CircleSessionId equals s.Id
                join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = s.CircleTeacherId }
                    equals new { c.EnrollmentId, c.AssignmentId }
                where r.DeletedAt == null && s.SessionDate >= f.From && s.SessionDate < f.Until
                select new { Key = f.Group == Breakdown.Teacher ? c.TeacherId : c.StudentId, r.Status };
            data.Attendance = await attendance.GroupBy(x => x.Key).Select(g => new AttendanceTotal(g.Key,
                g.Count(x => x.Status == AttendanceStatus.Present), g.Count(x => x.Status == AttendanceStatus.Absent),
                g.Count(x => x.Status == AttendanceStatus.Excused))).ToArrayAsync(ct);
        }

        if (f.Type is not ("recitations" or "revisions" or "attendance"))
        {
            var exams = from r in db.Examinations
                join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = r.CircleTeacherId }
                    equals new { c.EnrollmentId, c.AssignmentId }
                where r.DeletedAt == null && r.ExaminationAt >= f.FromUtc && r.ExaminationAt < f.UntilUtc
                select new { Key = f.Group == Breakdown.Student ? c.StudentId :
                    f.Group == Breakdown.Teacher ? c.TeacherId : c.CircleId, r.Result };
            data.Exams = await exams.GroupBy(x => x.Key).Select(g => new ExamTotal(g.Key,
                g.Count(x => x.Result == ExaminationResult.Passed), g.Count())).ToArrayAsync(ct);
        }

        if (f.Type is not ("students" or "recitations" or "revisions")) return;
        var recitation = from r in db.RecitationRecords
            join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = r.CircleTeacherId }
                equals new { c.EnrollmentId, c.AssignmentId }
            where r.DeletedAt == null && r.RecitationAt >= f.FromUtc && r.RecitationAt < f.UntilUtc
            select new { c.StudentId, r.FromPage, r.ToPage, CountsPages = r.Rating >= 1 && r.Rating <= 3, Kind = 1 };
        var revision = from r in db.RevisionRecords
            join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = r.CircleTeacherId }
                equals new { c.EnrollmentId, c.AssignmentId }
            where r.DeletedAt == null && r.RevisionAt >= f.FromUtc && r.RevisionAt < f.UntilUtc
            select new { c.StudentId, r.FromPage, r.ToPage, CountsPages = true, Kind = 2 };
        var ranges = f.Type switch
        {
            "recitations" => recitation,
            "revisions" => revision,
            _ => recitation.Concat(revision)
        };
        var pages = db.Database.SqlQuery<int>($"SELECT generate_series(1,604) AS \"Value\"");
        data.Pages = await ranges.GroupBy(x => new { x.StudentId, x.Kind })
            .Select(g => new PageTotal(g.Key.StudentId, g.Key.Kind, g.Count(),
                g.Sum(x => x.CountsPages ? (long)x.ToPage - x.FromPage + 1 : 0),
                pages.Count(p => ranges.Any(x => x.StudentId == g.Key.StudentId &&
                    x.Kind == g.Key.Kind && x.CountsPages && x.FromPage <= p && x.ToPage >= p)))).ToListAsync(ct);
    }
}
