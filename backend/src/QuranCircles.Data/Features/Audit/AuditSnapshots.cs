using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Audit;

// Resolve only missing snapshots, in the writer's transaction, including Identity's intermediate saves.
internal static class AuditSnapshots
{
    internal static async Task CompleteAsync(QuranCirclesDbContext db, CancellationToken ct)
    {
        var pending = db.ChangeTracker.Entries<AuditLog>()
            .Where(x => x.State == EntityState.Added).Select(x => x.Entity).ToArray();
        if (pending.Length == 0) return;

        var actors = pending.Select(x => x.UserId).Distinct().ToArray();
        var names = await db.Users.Where(u => actors.Contains(u.Id)).Select(u => new
        {
            u.Id,
            Name = db.Teachers.Where(t => t.UserId == u.Id).Select(t => t.FullName).FirstOrDefault()
                ?? db.Students.Where(s => s.UserId == u.Id).Select(s => s.FullName).FirstOrDefault()
                ?? db.Guardians.Where(g => g.UserId == u.Id).Select(g => g.FullName).FirstOrDefault()
                ?? u.UserName
        }).ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        foreach (var entry in pending)
            entry.ActorName = names[entry.UserId] ?? throw new InvalidOperationException("Missing audit actor.");

        // User events identify the affected account, which may differ from the actor.
        var accounts = pending.Where(x => x.EntityType == "User" && x.StudentId == null)
            .Select(x => (Log: x, UserId: Guid.Parse(x.EntityId))).ToArray();
        if (accounts.Length > 0)
        {
            var targets = accounts.Select(x => x.UserId).Distinct().ToArray();
            var profiles = await db.Students.Where(s => targets.Contains(s.UserId))
                .Select(s => new { s.UserId, s.Id, s.FullName }).ToDictionaryAsync(s => s.UserId, ct);
            foreach (var (log, userId) in accounts)
            {
                if (!profiles.TryGetValue(userId, out var student)) continue;
                log.StudentId = student.Id;
                log.StudentName = student.FullName;
            }
        }

        var missing = pending.Where(x => x.StudentId.HasValue && x.StudentName == null).ToArray();
        if (missing.Length == 0) return;
        var ids = missing.Select(x => x.StudentId!.Value).Distinct().ToArray();
        var students = await db.Students.Where(s => ids.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.FullName, ct);
        foreach (var log in missing) log.StudentName = students[log.StudentId!.Value];
    }
}
