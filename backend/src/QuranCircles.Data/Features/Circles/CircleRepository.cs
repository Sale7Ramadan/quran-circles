using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Circles.Models;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.Circles;

internal sealed class CircleRepository(QuranCirclesDbContext db) : ICircleRepository
{
    private IQueryable<Circle> Visible(MosqueScope scope, Guid mosqueId) =>
        db.Circles.Where(c => c.MosqueId == mosqueId && db.Mosques.Any(m =>
            m.Id == mosqueId && (scope.IsSuperAdmin || (m.IsActive && db.MosqueAdmins.Any(a =>
                a.MosqueId == m.Id && a.UserId == scope.UserId && a.EndedAt == null)))));

    private IQueryable<CircleTeacherEntry> Teachers(MosqueScope scope, Guid mosqueId, Guid circleId) =>
        from circle in Visible(scope, mosqueId)
        join assignment in db.CircleTeachers.AsNoTracking() on circle.Id equals assignment.CircleId
        join membership in db.TeacherMosques on assignment.TeacherMosqueId equals membership.Id
        join teacher in db.Teachers on membership.TeacherId equals teacher.Id
        join user in db.Users on teacher.UserId equals user.Id
        where circle.Id == circleId && assignment.MosqueId == mosqueId
        select new CircleTeacherEntry
        {
            Assignment = assignment, TeacherId = teacher.Id, FullName = teacher.FullName, IsAccountActive = user.IsActive
        };

    public async Task<CirclePage> ListAsync(MosqueScope scope, Guid mosqueId, int page, int pageSize,
        string? search, bool? isActive, CircleGender? gender, Guid? levelId, Guid? teacherId,
        string sortBy, bool descending, CancellationToken ct)
    {
        var query = Visible(scope, mosqueId).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c => c.Name.Contains(term));
        }
        if (isActive.HasValue) query = query.Where(c => c.IsActive == isActive);
        if (gender.HasValue) query = query.Where(c => c.Gender == gender);
        if (levelId.HasValue) query = query.Where(c => c.LevelId == levelId);
        if (teacherId.HasValue) query = query.Where(c => db.CircleTeachers.Any(a =>
            a.CircleId == c.Id && a.EndedAt == null && db.TeacherMosques.Any(m =>
                m.Id == a.TeacherMosqueId && m.TeacherId == teacherId)));
        int count = await query.CountAsync(ct);
        IOrderedQueryable<Circle> ordered = (sortBy, descending) switch
        {
            ("name", false) => query.OrderBy(c => c.Name),
            ("name", true) => query.OrderByDescending(c => c.Name),
            ("createdAt", false) => query.OrderBy(c => c.CreatedAt),
            _ => query.OrderByDescending(c => c.CreatedAt)
        };
        return new(await ordered.ThenBy(c => c.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct), count);
    }

    public Task<Circle?> GetAsync(MosqueScope scope, Guid mosqueId, Guid id, CancellationToken ct) =>
        Visible(scope, mosqueId).AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);

    public async Task<Circle?> LockAsync(MosqueScope scope, Guid mosqueId, Guid id, CancellationToken ct)
    {
        var circle = (await db.Circles.FromSql($"""
            SELECT c.*, c.xmin FROM "Circles" c WHERE c."Id" = {id} AND c."MosqueId" = {mosqueId}
              AND EXISTS (SELECT 1 FROM "Mosques" m WHERE m."Id" = c."MosqueId"
                AND ({scope.IsSuperAdmin} OR (m."IsActive" AND EXISTS (
                  SELECT 1 FROM "MosqueAdmins" a WHERE a."MosqueId" = m."Id"
                    AND a."UserId" = {scope.UserId} AND a."EndedAt" IS NULL))))
            FOR UPDATE OF c
            """).ToListAsync(ct)).SingleOrDefault();
        return circle != null && await Visible(scope, mosqueId).AnyAsync(c => c.Id == id, ct) ? circle : null;
    }

    public Task<bool> HasTeacherHistoryAsync(Guid circleId, CancellationToken ct) =>
        db.CircleTeachers.AnyAsync(a => a.CircleId == circleId, ct);

    public Task<CircleTeacherAssignment?> CurrentAssignmentAsync(Guid circleId, CancellationToken ct) =>
        db.CircleTeachers.SingleOrDefaultAsync(a => a.CircleId == circleId && a.EndedAt == null, ct);

    public Task<CircleTeacherEntry?> CurrentTeacherAsync(MosqueScope scope, Guid mosqueId, Guid circleId, CancellationToken ct) =>
        Teachers(scope, mosqueId, circleId).SingleOrDefaultAsync(t => t.Assignment.EndedAt == null, ct);

    public async Task<CircleTeacherPage> TeacherHistoryAsync(MosqueScope scope, Guid mosqueId, Guid circleId,
        int page, int pageSize, CancellationToken ct)
    {
        var query = Teachers(scope, mosqueId, circleId);
        int count = await query.CountAsync(ct);
        var items = await query.OrderByDescending(a => a.Assignment.AssignedAt).ThenBy(a => a.Assignment.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new(items, count);
    }

    public async Task<IReadOnlyList<CircleSchedule>> SchedulesAsync(MosqueScope scope, Guid mosqueId,
        Guid circleId, bool tracked, CancellationToken ct)
    {
        var query = from circle in Visible(scope, mosqueId)
                    join schedule in db.CircleSchedules on circle.Id equals schedule.CircleId
                    where circle.Id == circleId && schedule.ValidTo == null
                    select schedule;
        if (!tracked) query = query.AsNoTracking();
        return await query.OrderBy(s => s.DayOfWeek).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Circle>> LockForMembershipAsync(Guid mosqueId, Guid membershipId, CancellationToken ct) =>
        await db.Circles.FromSql($"""
            SELECT c.*, c.xmin FROM "Circles" c WHERE c."MosqueId" = {mosqueId}
              AND EXISTS (SELECT 1 FROM "CircleTeachers" a WHERE a."CircleId" = c."Id"
                AND a."TeacherMosqueId" = {membershipId} AND a."EndedAt" IS NULL)
            ORDER BY c."Id" FOR UPDATE OF c
            """).ToListAsync(ct);

    public async Task<IReadOnlyList<CircleTeacherAssignment>> AssignmentsForMembershipAsync(Guid membershipId, CancellationToken ct) =>
        await db.CircleTeachers.Where(a => a.TeacherMosqueId == membershipId && a.EndedAt == null)
            .OrderBy(a => a.CircleId).ToListAsync(ct);

    public async Task<IReadOnlyList<Circle>> LockForTeacherUserAsync(Guid userId, Guid? mosqueId, CancellationToken ct)
    {
        bool all = mosqueId == null;
        var target = mosqueId ?? Guid.Empty;
        // The caller already holds the account lock. Lock mosques before their circle roots.
        await db.Mosques.FromSql($"""
            SELECT m.*, m.xmin FROM "Mosques" m WHERE ({all} OR m."Id" = {target}) AND EXISTS (
              SELECT 1 FROM "Circles" c JOIN "CircleTeachers" a ON a."CircleId" = c."Id"
              JOIN "TeacherMosques" tm ON tm."Id" = a."TeacherMosqueId"
              JOIN "Teachers" t ON t."Id" = tm."TeacherId"
              WHERE c."MosqueId" = m."Id" AND c."IsActive" AND a."EndedAt" IS NULL AND t."UserId" = {userId})
            ORDER BY m."Id" FOR UPDATE OF m
            """).ToListAsync(ct);
        return await db.Circles.FromSql($"""
            SELECT c.*, c.xmin FROM "Circles" c WHERE c."IsActive" AND ({all} OR c."MosqueId" = {target})
              AND EXISTS (SELECT 1 FROM "CircleTeachers" a
                JOIN "TeacherMosques" tm ON tm."Id" = a."TeacherMosqueId"
                JOIN "Teachers" t ON t."Id" = tm."TeacherId"
                WHERE a."CircleId" = c."Id" AND a."EndedAt" IS NULL AND t."UserId" = {userId})
            ORDER BY c."Id" FOR UPDATE OF c
            """).ToListAsync(ct);
    }

    public void Add(Circle circle) => db.Circles.Add(circle);
    public void Touch(Circle circle) => db.Entry(circle).Property(c => c.UpdatedAt).IsModified = true;
    public void Remove(Circle circle) => db.Circles.Remove(circle);
    public void AddAssignment(CircleTeacherAssignment assignment) => db.CircleTeachers.Add(assignment);
    public void AddSchedule(CircleSchedule schedule) => db.CircleSchedules.Add(schedule);
    public Task RemoveDraftSchedulesAsync(Guid circleId, CancellationToken ct) =>
        db.CircleSchedules.Where(s => s.CircleId == circleId).ExecuteDeleteAsync(ct);

    public void AddSuspension(CircleSuspensionPeriod period) => db.CircleSuspensionPeriods.Add(period);

    public Task<CircleSuspensionPeriod?> OpenSuspensionAsync(Guid circleId, CancellationToken ct) =>
        db.CircleSuspensionPeriods.SingleOrDefaultAsync(p => p.CircleId == circleId && p.EndedAt == null, ct);
}
