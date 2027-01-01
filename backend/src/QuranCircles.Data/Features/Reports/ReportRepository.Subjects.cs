using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Reports.Models;
using QuranCircles.Data.Features.Students;

namespace QuranCircles.Data.Features.Reports;

internal sealed partial class ReportRepository
{
    private async Task<ReportData?> SubjectsAsync(ReportQuery f, string mosque, CancellationToken ct)
    {
        var staff = f.Reader.Role is "SuperAdmin" or "MosqueAdmin";
        var mine = f.Reader.Role == "Teacher";
        var members = Members(f.Reader, f.MosqueId);
        // A circle filter must never replace the personal/guardian relationship check.
        if (!staff && !mine && !await members.AnyAsync(m => m.StudentId == f.StudentId, ct)) return null;
        var circles = db.Circles.AsNoTracking().Where(c => c.MosqueId == f.MosqueId);
        if (f.LevelId.HasValue) circles = circles.Where(c => c.LevelId == f.LevelId);
        if (f.CircleId.HasValue) circles = circles.Where(c => c.Id == f.CircleId);

        var assignments = from a in db.CircleTeachers
                          join m in db.TeacherMosques on a.TeacherMosqueId equals m.Id
                          join t in db.Teachers on m.TeacherId equals t.Id
                          where a.MosqueId == f.MosqueId && (!mine || t.UserId == f.Reader.UserId) &&
                              (!f.TeacherId.HasValue || t.Id == f.TeacherId) &&
                              a.AssignedAt < f.UntilUtc && (a.EndedAt == null || a.EndedAt > f.FromUtc)
                          select new { a.CircleId, a.AssignedAt, a.EndedAt, TeacherId = t.Id, t.FullName };
        if (mine || f.TeacherId.HasValue)
            circles = circles.Where(c => assignments.Any(a => a.CircleId == c.Id));

        var enrolled = from e in db.StudentEnrollments
                       join m in db.StudentMosques on e.StudentMosqueId equals m.Id
                       where e.MosqueId == f.MosqueId && (!f.StudentId.HasValue || m.StudentId == f.StudentId) &&
                           e.EnrolledAt < f.UntilUtc && (e.EndedAt == null || e.EndedAt > f.FromUtc) &&
                           circles.Any(c => c.Id == e.CircleId)
                       select new { e.CircleId, m.StudentId, e.EnrolledAt, e.EndedAt };
        if (mine || f.TeacherId.HasValue)
            enrolled = enrolled.Where(e => assignments.Any(a => a.CircleId == e.CircleId &&
                (a.EndedAt == null || e.EnrolledAt < a.EndedAt) && (e.EndedAt == null || a.AssignedAt < e.EndedAt)));

        var selectedCircles = f.StudentId == null ? circles : circles.Where(c => enrolled.Any(e => e.CircleId == c.Id));
        var teachers = assignments.Where(a => selectedCircles.Any(c => c.Id == a.CircleId));
        if (f.StudentId.HasValue)
            teachers = teachers.Where(a => enrolled.Any(e => e.CircleId == a.CircleId &&
                (a.EndedAt == null || e.EnrolledAt < a.EndedAt) && (e.EndedAt == null || a.AssignedAt < e.EndedAt)));
        var students = db.Students.Where(s => enrolled.Any(e => e.StudentId == s.Id));
        if (!mine && f.TeacherId == null && f.CircleId == null && f.LevelId == null)
            students = db.Students.Where(s => members.Any(m => m.StudentId == s.Id &&
                (f.StudentId.HasValue || (m.JoinedAt < f.UntilUtc && (m.EndedAt == null || m.EndedAt > f.FromUtc)))) &&
                (!f.StudentId.HasValue || s.Id == f.StudentId));
        if (f.StudentId.HasValue && !await students.AnyAsync(ct) &&
            (!staff || f.History || !await members.AnyAsync(m => m.StudentId == f.StudentId, ct))) return null;
        if (f.CircleId.HasValue && !await (staff ? db.Circles.Where(c => c.MosqueId == f.MosqueId) : selectedCircles)
            .AnyAsync(c => c.Id == f.CircleId, ct)) return null;

        IQueryable<ReportName> subjects = f.Group switch
        {
            Breakdown.Circle => selectedCircles.OrderBy(c => c.Name).ThenBy(c => c.Id).Select(c => new ReportName(c.Id, c.Name)),
            Breakdown.Teacher => db.Teachers.Where(t => teachers.Any(a => a.TeacherId == t.Id))
                .OrderBy(t => t.FullName).ThenBy(t => t.Id).Select(t => new ReportName(t.Id, t.FullName)),
            _ => students.OrderBy(s => s.FullName).ThenBy(s => s.Id).Select(s => new ReportName(s.Id, s.FullName))
        };
        var total = await subjects.CountAsync(ct);
        if (f.Export && !f.History && total > f.Limit)
            return new ReportData { Mosque = mosque, Total = total, Rows = [] };
        var result = new ReportData
        {
            Mosque = mosque, Total = total,
            Rows = f.History ? await subjects.Take(1).ToArrayAsync(ct) :
                await subjects.Skip(f.Offset).Take(f.Limit).ToArrayAsync(ct)
        };
        if (f.Export)
        {
            // Captions come from authorized records in this snapshot, never from client-provided labels.
            if (f.CircleId.HasValue)
                result.CircleName = await db.Circles.Where(c => c.MosqueId == f.MosqueId && c.Id == f.CircleId)
                    .Select(c => c.Name).SingleOrDefaultAsync(ct);
            if (f.LevelId.HasValue)
                result.LevelName = await db.CircleLevels.Where(l => l.MosqueId == f.MosqueId && l.Id == f.LevelId &&
                    (staff || selectedCircles.Any())).Select(l => l.Name).SingleOrDefaultAsync(ct);
            if (f.TeacherId.HasValue)
                result.TeacherName = await db.Teachers.Where(t => t.Id == f.TeacherId && (staff || t.UserId == f.Reader.UserId)
                    && db.TeacherMosques.Any(m => m.MosqueId == f.MosqueId && m.TeacherId == t.Id))
                    .Select(t => t.FullName).SingleOrDefaultAsync(ct);
            if (f.StudentId.HasValue && !f.History)
                result.StudentName = await students.Select(s => s.FullName).SingleOrDefaultAsync(ct);
        }
        if (staff && f.Type == "overview" && f.CircleId == null && f.LevelId == null &&
            f.TeacherId == null && f.StudentId == null)
        {
            // Current memberships are independent of the date range and the displayed page.
            var active = members.Where(m => m.EndedAt == null && m.Status == StudentMembershipStatus.Active);
            var withoutCircle = active.Where(m => !db.StudentEnrollments.Any(e =>
                e.MosqueId == f.MosqueId && e.StudentMosqueId == m.Id && e.EndedAt == null));
            result.Current = new(
                await active.Select(m => m.StudentId).Distinct().CountAsync(ct),
                await db.TeacherMosques.Where(m => m.MosqueId == f.MosqueId && m.EndedAt == null)
                    .Select(m => m.TeacherId).Distinct().CountAsync(ct),
                await circles.CountAsync(c => c.IsActive, ct),
                await withoutCircle.Select(m => m.StudentId).Distinct().CountAsync(ct));
        }

        var ids = result.Rows.Select(r => r.Id).ToArray();
        if (f.Group == Breakdown.Circle)
        {
            // The date filter applies to activity, not to the current rosters.
            var currentCircles = circles.Where(c => ids.Contains(c.Id));
            if (mine)
                currentCircles = currentCircles.Where(c => db.CircleTeachers.Any(a =>
                    a.CircleId == c.Id && a.EndedAt == null && db.TeacherMosques.Any(m =>
                        m.Id == a.TeacherMosqueId && m.EndedAt == null &&
                        db.Teachers.Any(t => t.Id == m.TeacherId && t.UserId == f.Reader.UserId))));
            var currentStudents = from e in db.StudentEnrollments
                                  join m in db.StudentMosques on e.StudentMosqueId equals m.Id
                                  where e.MosqueId == f.MosqueId && e.EndedAt == null &&
                                      m.Status == StudentMembershipStatus.Active && m.EndedAt == null
                                  select new { e.CircleId, m.StudentId };
            result.CurrentStudentCounts = await currentCircles.Select(c => new
                {
                    c.Id,
                    Count = currentStudents.Where(e => e.CircleId == c.Id).Select(e => e.StudentId).Distinct().Count()
                })
                .ToDictionaryAsync(x => x.Id, x => x.Count, ct);
            if (staff && f.TeacherId == null && f.StudentId == null)
            {
                result.CurrentTeachers = await (from a in db.CircleTeachers
                    join m in db.TeacherMosques on a.TeacherMosqueId equals m.Id
                    join t in db.Teachers on m.TeacherId equals t.Id
                    where ids.Contains(a.CircleId) && a.EndedAt == null
                    select new { a.CircleId, t.FullName }).ToDictionaryAsync(t => t.CircleId, t => t.FullName, ct);
                result.Timetable = new(
                    await selectedCircles.Where(c => ids.Contains(c.Id)).ToArrayAsync(ct),
                    await db.CircleSchedules.AsNoTracking().Where(s => ids.Contains(s.CircleId)).ToArrayAsync(ct),
                    await db.CircleSuspensionPeriods.AsNoTracking().Where(p => ids.Contains(p.CircleId)).ToArrayAsync(ct),
                    await db.CircleSessions.Where(s => ids.Contains(s.CircleId) && s.SessionDate >= f.From &&
                        s.SessionDate < f.Until && db.AttendanceRecords.Any(r => r.CircleSessionId == s.Id && r.DeletedAt == null))
                        .Select(s => new RecordedDay(s.CircleId, s.SessionDate)).ToArrayAsync(ct));
            }
        }
        return result;
    }
}
