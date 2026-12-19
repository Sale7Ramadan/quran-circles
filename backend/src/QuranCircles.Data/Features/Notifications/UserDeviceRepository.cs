using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Notifications;

internal sealed class UserDeviceRepository(QuranCirclesDbContext db) : IUserDeviceRepository
{
    public async Task DisableForSessionsAsync(Guid userId, Guid? only, Guid? except, DateTime now, CancellationToken ct)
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
                .SetProperty(o => o.LastError, "SessionRevoked"), ct);
    }
}
