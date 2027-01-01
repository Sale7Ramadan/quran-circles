using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.Mosques;

internal sealed class MosqueRepository(QuranCirclesDbContext db) : IMosqueRepository
{
    private IQueryable<Mosque> Visible(MosqueScope scope) => db.Mosques.Where(m =>
        scope.IsSuperAdmin || (m.IsActive && db.MosqueAdmins.Any(a =>
            a.MosqueId == m.Id && a.UserId == scope.UserId && a.EndedAt == null)));

    public async Task<MosquePage> ListAsync(MosqueScope scope, int page, int pageSize, string? search,
        bool? isActive, string sortBy, bool descending, CancellationToken ct)
    {
        var query = Visible(scope).AsNoTracking();
        if (isActive.HasValue) query = query.Where(m => m.IsActive == isActive.Value);
        if (!string.IsNullOrEmpty(search)) query = query.Where(m => m.Name.Contains(search));
        int total = await query.CountAsync(ct);

        IOrderedQueryable<Mosque> ordered = (sortBy, descending) switch
        {
            ("name", false) => query.OrderBy(m => m.Name),
            ("name", true) => query.OrderByDescending(m => m.Name),
            ("createdAt", false) => query.OrderBy(m => m.CreatedAt),
            _ => query.OrderByDescending(m => m.CreatedAt)
        };
        var items = await ordered.ThenBy(m => m.Id).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(m => new MosqueListItem(m.Id, m.Name, m.Address, m.PhoneNumber, m.IsActive, m.CreatedAt, m.Version))
            .ToListAsync(ct);
        return new MosquePage(items, total);
    }

    public Task<Mosque?> GetAsync(MosqueScope scope, Guid id, CancellationToken ct) =>
        Visible(scope).AsNoTracking().SingleOrDefaultAsync(m => m.Id == id, ct);

    public async Task<Mosque?> LockAsync(MosqueScope scope, Guid id, CancellationToken ct)
    {
        var mosque = (await db.Mosques.FromSql($"""
            SELECT m.*, m.xmin FROM "Mosques" m WHERE m."Id" = {id}
              AND ({scope.IsSuperAdmin} OR (m."IsActive" AND EXISTS (
                SELECT 1 FROM "MosqueAdmins" a WHERE a."MosqueId" = m."Id"
                  AND a."UserId" = {scope.UserId} AND a."EndedAt" IS NULL)))
            FOR UPDATE OF m
            """).ToListAsync(ct)).SingleOrDefault();

        // Waiting for the row lock may outlive a revoked assignment.
        // A separate statement sees its committed state under Read Committed.
        if (mosque == null || !await Visible(scope).AnyAsync(m => m.Id == id, ct)) return null;
        return mosque;
    }

    // Hold the single-mosque condition and admin assignment through the edit.
    public Task LockEducationCatalogScopeAsync(CancellationToken ct) =>
        db.Database.ExecuteSqlRawAsync("""LOCK TABLE "Mosques", "MosqueAdmins" IN SHARE MODE""", ct);

    public Task<Guid?> SoleManagedMosqueAsync(Guid userId, CancellationToken ct) =>
        Visible(new MosqueScope(userId, false))
            .Where(mosque => !db.Mosques.Any(other => other.Id != mosque.Id))
            .Select(mosque => (Guid?)mosque.Id)
            .SingleOrDefaultAsync(ct);

    public Task<string?> LearnerLogoAsync(Guid mosqueId, Guid userId, string role, CancellationToken ct)
    {
        var mosque = db.Mosques.AsNoTracking().Where(m => m.Id == mosqueId && m.IsActive);
        var scoped = role switch
        {
            "Teacher" => mosque.Where(m => db.TeacherMosques.Any(member =>
                member.MosqueId == m.Id && member.EndedAt == null &&
                db.Teachers.Any(teacher => teacher.Id == member.TeacherId && teacher.UserId == userId))),
            "Student" => mosque.Where(m => db.StudentMosques.Any(member =>
                member.MosqueId == m.Id && member.EndedAt == null &&
                db.Students.Any(student => student.Id == member.StudentId && student.UserId == userId))),
            "Guardian" => mosque.Where(m => db.StudentMosques.Any(member =>
                member.MosqueId == m.Id && member.EndedAt == null &&
                db.StudentGuardians.Any(link => link.StudentId == member.StudentId && link.EndedAt == null &&
                    db.Guardians.Any(guardian => guardian.Id == link.GuardianId && guardian.UserId == userId)))),
            _ => mosque.Where(_ => false)
        };
        return scoped.Select(m => m.LogoPath).SingleOrDefaultAsync(ct);
    }

    public Task<bool> UsesLogoAsync(string key, CancellationToken ct) =>
        db.Mosques.AnyAsync(m => m.LogoPath == key, ct);

    public void Add(Mosque mosque) => db.Mosques.Add(mosque);

    public void ExpectVersion(Mosque mosque, uint version) =>
        db.Entry(mosque).Property(m => m.Version).OriginalValue = version;

}
