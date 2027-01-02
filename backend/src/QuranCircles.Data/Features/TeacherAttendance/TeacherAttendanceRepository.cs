using System.Data;
using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.TeacherAttendance;

internal sealed class TeacherAttendanceRepository(QuranCirclesDbContext db) : ITeacherAttendanceRepository
{
    public Task<TeacherCheckIn?> FindAsync(Guid circleId, DateOnly date, CancellationToken ct) =>
        db.TeacherCheckIns.AsNoTracking().SingleOrDefaultAsync(x => x.CircleId == circleId && x.Date == date, ct);

    public void Add(TeacherCheckIn submission) => db.TeacherCheckIns.Add(submission);

    public async Task<TeacherAttendanceData?> ReportAsync(EducationReader actor, TeacherAttendanceScope scope, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        if (!await db.Mosques.AnyAsync(m => m.Id == scope.MosqueId &&
            (actor.Role == "SuperAdmin" || (actor.Role == "MosqueAdmin" && m.IsActive &&
             db.MosqueAdmins.Any(a => a.MosqueId == m.Id && a.UserId == actor.UserId && a.EndedAt == null))), ct))
            return null;

        var allAssignments = from a in db.CircleTeachers
            join c in db.Circles on a.CircleId equals c.Id
            join m in db.TeacherMosques on a.TeacherMosqueId equals m.Id
            join t in db.Teachers on m.TeacherId equals t.Id
            where a.MosqueId == scope.MosqueId
            select new
            {
                a.Id, CircleId = c.Id, TeacherId = t.Id, TeacherName = t.FullName, CircleName = c.Name,
                From = a.AssignedAt > m.JoinedAt ? a.AssignedAt : m.JoinedAt,
                Until = !a.EndedAt.HasValue ? m.EndedAt : !m.EndedAt.HasValue || a.EndedAt < m.EndedAt ? a.EndedAt : m.EndedAt
            };
        var assignments = allAssignments.Where(a => !scope.TeacherId.HasValue || a.TeacherId == scope.TeacherId);
        var window = assignments.Where(a => a.From < scope.UntilUtc && (!a.Until.HasValue || a.Until > scope.FromUtc));
        var circles = window.Select(a => a.CircleId).Distinct();
        var submissions = await db.TeacherCheckIns.AsNoTracking()
            .Where(x => x.Date >= scope.From && x.Date < scope.Until && allAssignments.Any(a => a.Id == x.CircleTeacherId))
            .ToArrayAsync(ct);
        var schedules = await db.CircleSchedules.AsNoTracking()
            .Where(x => circles.Contains(x.CircleId) && x.ValidFrom < scope.UntilUtc
                && (!x.ValidTo.HasValue || x.ValidTo > scope.FromUtc))
            .ToArrayAsync(ct);
        var suspensions = await db.CircleSuspensionPeriods.AsNoTracking()
            .Where(x => circles.Contains(x.CircleId) && x.StartedAt < scope.UntilUtc
                && (!x.EndedAt.HasValue || x.EndedAt > scope.FromUtc))
            .ToArrayAsync(ct);
        var used = submissions.Select(x => x.CircleTeacherId).Distinct().ToArray();
        var teachers = await assignments.Where(a => used.Contains(a.Id) ||
            (a.From < scope.UntilUtc && (!a.Until.HasValue || a.Until > scope.FromUtc)))
            .Select(a => new TeacherAttendanceAssignment(a.Id, a.CircleId, a.TeacherId, a.TeacherName, a.CircleName,
                a.From, a.Until)).ToArrayAsync(ct);
        await transaction.CommitAsync(ct);
        return new(teachers, schedules, suspensions, submissions);
    }
}
