using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Notifications;

internal sealed class UserDeviceRepository(QuranCirclesDbContext db) : IUserDeviceRepository
{
    public async Task DisableForSessionsAsync(Guid userId, Guid? only, Guid? except, DateTime now, CancellationToken ct,
        string lastError = "SessionRevoked")
    {
        if (db.Database.CurrentTransaction == null)
            throw new InvalidOperationException("Device invalidation requires the session operation's transaction.");
        var target = db.UserDevices.Where(d => d.UserId == userId);
        if (only.HasValue) target = target.Where(d => d.SessionId == only.Value);
        if (except.HasValue) target = target.Where(d => d.SessionId != except.Value);
        await target.Where(d => d.IsActive).ExecuteUpdateAsync(set => set
            .SetProperty(d => d.IsActive, false).SetProperty(d => d.FirebaseInstallationId, (string?)null), ct);
        await db.NotificationOutbox.Where(o => (o.Status == OutboxStatus.Pending || o.Status == OutboxStatus.Processing) &&
                target.Any(d => d.Id == o.UserDeviceId))
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, OutboxStatus.Cancelled)
                .SetProperty(o => o.NextAttemptAt, (DateTime?)null).SetProperty(o => o.LeaseUntil, (DateTime?)null)
                .SetProperty(o => o.ClaimToken, (Guid?)null).SetProperty(o => o.ProcessedAt, now)
                .SetProperty(o => o.LastError, lastError), ct);
    }

    public Task<UserDevice?> FindActiveBySessionAsync(Guid sessionId, CancellationToken ct) =>
        db.UserDevices.AsNoTracking().SingleOrDefaultAsync(d => d.SessionId == sessionId && d.IsActive, ct);

    public Task<UserDevice?> FindActiveByFidAsync(string fid, CancellationToken ct) =>
        db.UserDevices.AsNoTracking().SingleOrDefaultAsync(d => d.FirebaseInstallationId == fid && d.IsActive, ct);

    public Task LockUsersAsync(Guid[] userIds, CancellationToken ct)
    {
        RequireTransaction();
        if (userIds.Length == 0) return Task.CompletedTask;
        return db.Database.ExecuteSqlAsync($"""
            SELECT "Id" FROM "AspNetUsers" WHERE "Id" = ANY({userIds}) ORDER BY "Id" FOR UPDATE
            """, ct);
    }

    public Task LockSessionsAsync(Guid[] sessionIds, CancellationToken ct)
    {
        RequireTransaction();
        if (sessionIds.Length == 0) return Task.CompletedTask;
        return db.Database.ExecuteSqlAsync($"""
            SELECT "Id" FROM "UserSessions" WHERE "Id" = ANY({sessionIds}) ORDER BY "Id" FOR UPDATE
            """, ct);
    }

    public Task<List<UserDevice>> LockActiveConflictsAsync(Guid sessionId, string fid, CancellationToken ct)
    {
        RequireTransaction();
        return db.UserDevices.FromSql($"""
            SELECT * FROM "UserDevices"
            WHERE "IsActive" AND ("SessionId" = {sessionId} OR "FirebaseInstallationId" = {fid})
            ORDER BY "Id" FOR UPDATE
            """).ToListAsync(ct);
    }

    public Task CancelIncompleteAsync(Guid[] deviceIds, DateTime now, string lastError, CancellationToken ct)
    {
        RequireTransaction();
        if (deviceIds.Length == 0) return Task.CompletedTask;
        return db.NotificationOutbox.Where(o => deviceIds.Contains(o.UserDeviceId) &&
                (o.Status == OutboxStatus.Pending || o.Status == OutboxStatus.Processing))
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, OutboxStatus.Cancelled)
                .SetProperty(o => o.NextAttemptAt, (DateTime?)null).SetProperty(o => o.LeaseUntil, (DateTime?)null)
                .SetProperty(o => o.ClaimToken, (Guid?)null).SetProperty(o => o.ProcessedAt, now)
                .SetProperty(o => o.LastError, lastError), ct);
    }

    public Task<string?> SessionDeviceNameAsync(Guid userId, Guid sessionId, CancellationToken ct) =>
        db.UserSessions.Where(s => s.Id == sessionId && s.UserId == userId).Select(s => s.DeviceName).SingleOrDefaultAsync(ct);

    public void Add(UserDevice device)
    {
        RequireTransaction();
        db.UserDevices.Add(device);
    }

    private void RequireTransaction()
    {
        if (db.Database.CurrentTransaction == null)
            throw new InvalidOperationException("Device registration requires the caller's database transaction.");
    }
}
