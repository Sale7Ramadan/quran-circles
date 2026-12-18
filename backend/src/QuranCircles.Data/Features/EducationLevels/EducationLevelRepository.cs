using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.EducationLevels;

internal sealed class EducationLevelRepository(QuranCirclesDbContext db) : IEducationLevelRepository
{
    public async Task<IReadOnlyList<EducationLevel>> ListAsync(bool? isActive, CancellationToken ct)
    {
        var query = db.EducationLevels.AsNoTracking();
        if (isActive.HasValue) query = query.Where(l => l.IsActive == isActive.Value);
        return await query.OrderBy(l => l.DisplayOrder).ThenBy(l => l.Id).ToListAsync(ct);
    }

    public async Task<EducationLevel?> LockAsync(int id, CancellationToken ct) =>
        (await db.EducationLevels.FromSql($"""
            SELECT l.*, l.xmin FROM "EducationLevels" l WHERE l."Id" = {id} FOR UPDATE OF l
            """).ToListAsync(ct)).SingleOrDefault();

    public void Add(EducationLevel level) => db.EducationLevels.Add(level);
    public void Remove(EducationLevel level) => db.EducationLevels.Remove(level);
}
