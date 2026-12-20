using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.CircleLevels;

internal sealed class CircleLevelRepository(QuranCirclesDbContext db) : ICircleLevelRepository
{
    private IQueryable<CircleLevel> Visible(MosqueScope scope, Guid mosqueId) =>
        db.CircleLevels.Where(l => l.MosqueId == mosqueId && db.Mosques.Any(m =>
            m.Id == mosqueId && (scope.IsSuperAdmin || (m.IsActive && db.MosqueAdmins.Any(a =>
                a.MosqueId == m.Id && a.UserId == scope.UserId && a.EndedAt == null)))));

    public async Task<IReadOnlyList<CircleLevel>> ListAsync(MosqueScope scope, Guid mosqueId,
        bool? isActive, CancellationToken ct)
    {
        var query = Visible(scope, mosqueId).AsNoTracking();
        if (isActive.HasValue) query = query.Where(l => l.IsActive == isActive.Value);
        return await query.OrderBy(l => l.DisplayOrder).ThenBy(l => l.Id).ToListAsync(ct);
    }

    public Task<CircleLevel?> GetAsync(MosqueScope scope, Guid mosqueId, Guid id, CancellationToken ct) =>
        Visible(scope, mosqueId).AsNoTracking().SingleOrDefaultAsync(l => l.Id == id, ct);

    public async Task<CircleLevel?> LockAsync(MosqueScope scope, Guid mosqueId, Guid id, CancellationToken ct)
    {
        var level = (await db.CircleLevels.FromSql($"""
            SELECT l.*, l.xmin FROM "CircleLevels" l WHERE l."Id" = {id} AND l."MosqueId" = {mosqueId}
              AND EXISTS (SELECT 1 FROM "Mosques" m WHERE m."Id" = l."MosqueId"
                AND ({scope.IsSuperAdmin} OR (m."IsActive" AND EXISTS (
                  SELECT 1 FROM "MosqueAdmins" a WHERE a."MosqueId" = m."Id"
                    AND a."UserId" = {scope.UserId} AND a."EndedAt" IS NULL))))
            FOR UPDATE OF l
            """).ToListAsync(ct)).SingleOrDefault();
        return level != null && await Visible(scope, mosqueId).AnyAsync(l => l.Id == id, ct) ? level : null;
    }

    public void Add(CircleLevel level) => db.CircleLevels.Add(level);
    public void Remove(CircleLevel level) => db.CircleLevels.Remove(level);
}
