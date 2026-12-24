using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Notifications.Models;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Notifications;

internal sealed class NotificationDispatchRepository(QuranCirclesDbContext db) : INotificationDispatchRepository
{
    public Task FailExpiredAsync(DateTime now, int maxAttempts, TimeSpan maxAge, CancellationToken ct)
    {
        var ageBoundary = now - maxAge;
        return db.NotificationOutbox.Where(o =>
                (o.Status == OutboxStatus.Pending || (o.Status == OutboxStatus.Processing && o.LeaseUntil <= now)) &&
                (o.AttemptCount >= maxAttempts || o.CreatedAt <= ageBoundary))
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, OutboxStatus.Failed)
                .SetProperty(o => o.NextAttemptAt, (DateTime?)null).SetProperty(o => o.LeaseUntil, (DateTime?)null)
                .SetProperty(o => o.ClaimToken, (Guid?)null).SetProperty(o => o.ProcessedAt, now)
                .SetProperty(o => o.LastError, "DispatchExpired"), ct);
    }

    public async Task<ClaimedOutboxTask?> ClaimDueAsync(DateTime now, DateTime leaseUntil, CancellationToken ct)
    {
        var token = Guid.NewGuid();
        var claimed = await db.Database.SqlQuery<ClaimedOutboxTask>($"""
            UPDATE "NotificationOutbox" AS o
            SET "Status" = 2, "ClaimToken" = {token}, "LeaseUntil" = {leaseUntil}, "NextAttemptAt" = NULL
            WHERE o."Id" = (
                SELECT i."Id" FROM "NotificationOutbox" AS i
                WHERE (i."Status" = 1 AND i."NextAttemptAt" <= {now})
                   OR (i."Status" = 2 AND i."LeaseUntil" <= {now})
                ORDER BY COALESCE(i."NextAttemptAt", i."LeaseUntil"), i."Id"
                FOR UPDATE SKIP LOCKED
                LIMIT 1
            )
            RETURNING o."Id", o."NotificationId", o."UserDeviceId", o."RecipientUserId",
                o."ClaimToken", o."AttemptCount", o."CreatedAt", o."LeaseUntil"
            """).ToListAsync(ct);
        return claimed.SingleOrDefault();
    }

    public async Task<OutboxDispatchTarget?> LoadTargetAsync(Guid taskId, Guid claimToken, DateTime now, CancellationToken ct)
    {
        var idleBoundary = now.AddDays(-30);
        var rows = await db.Database.SqlQuery<OutboxDispatchTarget>($"""
            SELECT o."Id" AS "TaskId", o."NotificationId", o."UserDeviceId", o."RecipientUserId",
                d."SessionId", d."FirebaseInstallationId", d."IsActive" AS "DeviceActive",
                (s."RevokedAt" IS NULL AND s."ExpiresAt" > {now} AND s."LastUsedAt" > {idleBoundary}
                    AND u."IsActive" AND EXISTS (
                        SELECT 1 FROM "AspNetUserRoles" ur JOIN "AspNetRoles" r ON r."Id" = ur."RoleId"
                        WHERE ur."UserId" = u."Id" AND r."Name" = 'Guardian')) AS "SessionLive",
                (n."StudentGuardianId" IS NOT NULL AND EXISTS (
                    SELECT 1 FROM "StudentGuardians" g
                    JOIN "Guardians" gd ON gd."Id" = g."GuardianId"
                    WHERE g."Id" = n."StudentGuardianId" AND g."StudentId" = n."StudentId"
                      AND gd."UserId" = n."RecipientUserId" AND g."EndedAt" IS NULL)) AS "RecipientEligible",
                o."CreatedAt"
            FROM "NotificationOutbox" o
            JOIN "Notifications" n ON n."Id" = o."NotificationId" AND n."RecipientUserId" = o."RecipientUserId"
            JOIN "UserDevices" d ON d."Id" = o."UserDeviceId" AND d."UserId" = o."RecipientUserId"
            JOIN "UserSessions" s ON s."Id" = d."SessionId" AND s."UserId" = d."UserId"
            JOIN "AspNetUsers" u ON u."Id" = o."RecipientUserId"
            WHERE o."Id" = {taskId} AND o."ClaimToken" = {claimToken} AND o."Status" = 2 AND o."LeaseUntil" > {now}
            """).ToListAsync(ct);
        return rows.SingleOrDefault();
    }

    public async Task<bool> IncrementAttemptAsync(Guid taskId, Guid claimToken, DateTime now, CancellationToken ct) =>
        await db.NotificationOutbox.Where(o => o.Id == taskId && o.ClaimToken == claimToken &&
                o.Status == OutboxStatus.Processing && o.LeaseUntil > now)
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.AttemptCount, o => o.AttemptCount + 1), ct) == 1;

    public async Task<bool> CompleteAsync(Guid taskId, Guid claimToken, OutboxStatus status, DateTime now, string? lastError,
        DateTime? nextAttemptAt, CancellationToken ct)
    {
        var query = db.NotificationOutbox.Where(o => o.Id == taskId && o.ClaimToken == claimToken &&
            o.Status == OutboxStatus.Processing && o.LeaseUntil > now);
        if (status == OutboxStatus.Pending)
        {
            return await query.ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, OutboxStatus.Pending)
                .SetProperty(o => o.NextAttemptAt, nextAttemptAt).SetProperty(o => o.LeaseUntil, (DateTime?)null)
                .SetProperty(o => o.ClaimToken, (Guid?)null).SetProperty(o => o.ProcessedAt, (DateTime?)null)
                .SetProperty(o => o.LastError, lastError), ct) == 1;
        }

        return await query.ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, status)
            .SetProperty(o => o.NextAttemptAt, (DateTime?)null).SetProperty(o => o.LeaseUntil, (DateTime?)null)
            .SetProperty(o => o.ClaimToken, (Guid?)null).SetProperty(o => o.ProcessedAt, now)
            .SetProperty(o => o.LastError, status == OutboxStatus.Accepted ? null : lastError), ct) == 1;
    }

    public Task<bool> ReleaseAsync(Guid taskId, Guid claimToken, DateTime nextAttemptAt, CancellationToken ct) =>
        CompleteAsync(taskId, claimToken, OutboxStatus.Pending, nextAttemptAt, null, nextAttemptAt, ct);

    public async Task DisableInvalidDeviceAsync(Guid deviceId, Guid sessionId, string fid, DateTime now, CancellationToken ct)
    {
        var updated = await db.UserDevices.Where(d => d.Id == deviceId && d.SessionId == sessionId &&
                d.IsActive && d.FirebaseInstallationId == fid)
            .ExecuteUpdateAsync(set => set.SetProperty(d => d.IsActive, false)
                .SetProperty(d => d.FirebaseInstallationId, (string?)null), ct);
        if (updated == 0) return;
        await db.NotificationOutbox.Where(o => o.UserDeviceId == deviceId &&
                (o.Status == OutboxStatus.Pending || o.Status == OutboxStatus.Processing))
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, OutboxStatus.Cancelled)
                .SetProperty(o => o.NextAttemptAt, (DateTime?)null).SetProperty(o => o.LeaseUntil, (DateTime?)null)
                .SetProperty(o => o.ClaimToken, (Guid?)null).SetProperty(o => o.ProcessedAt, now)
                .SetProperty(o => o.LastError, "DeviceUnregistered"), ct);
    }

    public async Task<int> CleanupExpiredAsync(DateTime now, int batchSize, CancellationToken ct)
    {
        var ids = await db.Database.SqlQuery<Guid>($"""
            SELECT n."Id" AS "Value" FROM "Notifications" n
            WHERE n."CreatedAt" + INTERVAL '3 months' <= {now}
              AND NOT EXISTS (
                  SELECT 1 FROM "NotificationOutbox" o
                  WHERE o."NotificationId" = n."Id" AND o."Status" = 2 AND o."LeaseUntil" > {now})
            ORDER BY n."CreatedAt", n."Id"
            FOR UPDATE SKIP LOCKED
            LIMIT {batchSize}
            """).ToListAsync(ct);
        if (ids.Count == 0) return 0;
        await db.NotificationOutbox.Where(o => ids.Contains(o.NotificationId)).ExecuteDeleteAsync(ct);
        await db.Notifications.Where(n => ids.Contains(n.Id)).ExecuteDeleteAsync(ct);
        return ids.Count;
    }
}
