using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Audit.Models;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Audit;

internal sealed class AuditRepository(QuranCirclesDbContext db) : IAuditRepository
{
    public void Append(AuditLog entry) => db.AuditLogs.Add(entry);

    private IQueryable<Guid> AllowedMosques(AuditScope scope)
    {
        var mosques = db.Mosques.Where(m => m.Id == scope.MosqueId);
        if (scope.ManagerId.HasValue)
            mosques = mosques.Where(m => m.IsActive && db.MosqueAdmins.Any(a => a.MosqueId == m.Id &&
                a.UserId == scope.ManagerId && a.EndedAt == null));
        return mosques.Select(m => m.Id);
    }

    private IQueryable<AuditLog> Visible(AuditScope scope)
    {
        var logs = db.AuditLogs.AsNoTracking();
        if (scope.MosqueId == null && scope.ManagerId == null) return logs;
        var allowed = AllowedMosques(scope);
        return logs.Where(x => x.MosqueId.HasValue && allowed.Contains(x.MosqueId.Value));
    }

    private IQueryable<AuditEntry> Project(IQueryable<AuditLog> logs, bool detail) =>
        logs.Select(x => new AuditEntry(x.Id, x.UserId, x.ActorName, x.StudentId, x.StudentName, x.MosqueId,
            db.Mosques.Where(m => m.Id == x.MosqueId).Select(m => m.Name).FirstOrDefault(),
            x.Action, x.EntityType, x.EntityId, x.CreatedAt, detail ? x.OldValues : null, detail ? x.NewValues : null));

    public Task<AuditEntry?> FindAsync(AuditScope scope, long id, CancellationToken ct) =>
        Project(Visible(scope).Where(x => x.Id == id), true).SingleOrDefaultAsync(ct);

    public async Task<AuditResults?> ListAsync(AuditQuery q, CancellationToken ct)
    {
        if (q.Scope.MosqueId.HasValue && !await AllowedMosques(q.Scope).AnyAsync(ct)) return null;
        var rows = Visible(q.Scope);
        if (q.UserId.HasValue) rows = rows.Where(x => x.UserId == q.UserId);
        if (q.StudentId.HasValue) rows = rows.Where(x => x.StudentId == q.StudentId);
        if (q.ActorName != null) rows = rows.Where(x => x.ActorName != null && x.ActorName.Contains(q.ActorName));
        if (q.StudentName != null)
            rows = rows.Where(x => (x.StudentName != null && x.StudentName.Contains(q.StudentName)) ||
                db.Students.Any(s => s.Id == x.StudentId && s.FullName.Contains(q.StudentName) &&
                    (!q.Scope.ManagerId.HasValue || db.StudentMosques.Any(m => m.StudentId == s.Id &&
                        m.MosqueId == x.MosqueId && m.EndedAt == null))));
        if (q.Action.HasValue) rows = rows.Where(x => x.Action == q.Action);
        if (q.EntityType != null) rows = rows.Where(x => x.EntityType == q.EntityType);
        if (q.EntityId != null) rows = rows.Where(x => x.EntityId == q.EntityId);
        if (q.FromUtc.HasValue) rows = rows.Where(x => x.CreatedAt >= q.FromUtc);
        if (q.UntilUtc.HasValue) rows = rows.Where(x => x.CreatedAt < q.UntilUtc);
        var total = await rows.CountAsync(ct);
        var page = rows.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Skip(q.Offset).Take(q.Limit);
        return new(total, await Project(page, false).ToArrayAsync(ct));
    }
}
