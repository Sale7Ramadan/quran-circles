using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Notifications.Models;

namespace QuranCircles.Data.Features.Notifications;

internal sealed class NotificationRepository(QuranCirclesDbContext db) : INotificationRepository
{
    private void RequireTransaction()
    {
        if (db.Database.CurrentTransaction == null)
            throw new InvalidOperationException("Notification staging requires the caller's database transaction.");
    }

    public async Task LockStudentsAsync(Guid[] studentIds, CancellationToken ct)
    {
        RequireTransaction();
        var locked = await db.Database.SqlQuery<Guid>($"""
            SELECT "Id" AS "Value" FROM "Students"
            WHERE "Id" = ANY({studentIds}) ORDER BY "Id" FOR UPDATE
            """).ToListAsync(ct);
        if (locked.Count != studentIds.Length)
            throw new InvalidOperationException("Notification event references an unknown student.");
    }

    public async Task<bool> StudentsBelongToMosqueAsync(Guid mosqueId, Guid[] studentIds, DateTime now, CancellationToken ct) =>
        await db.StudentMosques.CountAsync(m => m.MosqueId == mosqueId && studentIds.Contains(m.StudentId) &&
            m.Status == StudentMembershipStatus.Active && m.EndedAt == null && m.JoinedAt <= now, ct) == studentIds.Length;

    public Task<List<NotificationRecipient>> RecipientsAsync(Guid mosqueId, Guid[] studentIds, DateTime now, CancellationToken ct) =>
        (from relation in db.StudentGuardians
         join student in db.Students on relation.StudentId equals student.Id
         join guardian in db.Guardians on relation.GuardianId equals guardian.Id
         join user in db.Users on guardian.UserId equals user.Id
         join roleLink in db.UserRoles on user.Id equals roleLink.UserId
         join role in db.Roles on roleLink.RoleId equals role.Id
         where studentIds.Contains(student.Id) && relation.EndedAt == null && relation.LinkedAt <= now &&
             user.IsActive && role.Name == "Guardian" &&
             db.Mosques.Any(m => m.Id == mosqueId && m.IsActive) &&
             db.StudentMosques.Any(m => m.StudentId == student.Id && m.MosqueId == mosqueId &&
                 m.EndedAt == null && m.Status == StudentMembershipStatus.Active && m.JoinedAt <= now)
         select new NotificationRecipient(student.Id, student.FullName, relation.Id, user.Id)).ToListAsync(ct);

    public Task LockRecipientsAsync(Guid[] userIds, CancellationToken ct)
    {
        RequireTransaction();
        if (userIds.Length == 0) return Task.CompletedTask;
        // Take FK-compatible user locks before device locks. Logout locks the user before devices.
        return db.Database.ExecuteSqlAsync($"""
            SELECT "Id" FROM "AspNetUsers" WHERE "Id" = ANY({userIds}) ORDER BY "Id" FOR KEY SHARE
            """, ct);
    }

    public Task<List<NotificationDevice>> LockDevicesAsync(Guid[] userIds, DateTime now, CancellationToken ct)
    {
        RequireTransaction();
        if (userIds.Length == 0) return Task.FromResult(new List<NotificationDevice>());
        var idleBoundary = now.AddDays(-30);
        return db.Database.SqlQuery<NotificationDevice>($"""
            SELECT d."Id", d."UserId" FROM "UserDevices" d
            JOIN "UserSessions" s ON s."Id" = d."SessionId" AND s."UserId" = d."UserId"
            JOIN "AspNetUsers" u ON u."Id" = d."UserId"
            WHERE d."UserId" = ANY({userIds}) AND d."IsActive" AND d."FirebaseInstallationId" IS NOT NULL
              AND s."RevokedAt" IS NULL AND s."ExpiresAt" > {now} AND s."LastUsedAt" > {idleBoundary}
              AND u."IsActive" AND EXISTS (
                  SELECT 1 FROM "AspNetUserRoles" ur JOIN "AspNetRoles" r ON r."Id" = ur."RoleId"
                  WHERE ur."UserId" = u."Id" AND r."Name" = 'Guardian')
            ORDER BY d."Id" FOR UPDATE OF d
            """).ToListAsync(ct);
    }

    public void Add(Notification notification)
    {
        RequireTransaction();
        db.Notifications.Add(notification);
    }

    public void Add(NotificationOutbox task)
    {
        RequireTransaction();
        db.NotificationOutbox.Add(task);
    }

    public Task CancelForLinkAsync(Guid linkId, DateTime now, CancellationToken ct)
    {
        RequireTransaction();
        return db.NotificationOutbox.Where(o => (o.Status == OutboxStatus.Pending || o.Status == OutboxStatus.Processing) &&
                db.Notifications.Any(n => n.Id == o.NotificationId && n.StudentGuardianId == linkId))
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, OutboxStatus.Cancelled)
                .SetProperty(o => o.NextAttemptAt, (DateTime?)null).SetProperty(o => o.LeaseUntil, (DateTime?)null)
                .SetProperty(o => o.ClaimToken, (Guid?)null).SetProperty(o => o.ProcessedAt, now)
                .SetProperty(o => o.LastError, "GuardianLinkEnded"), ct);
    }
}
