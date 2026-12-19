using QuranCircles.Data.Features.Notifications;

namespace QuranCircles.BS.Features.Notifications;

// Internal use case helper: the education service owns actor/resource authorization, the
// existing role-assignment guard and transaction, and stages only actual persisted changes.
// It must lock all affected students in ID order before changing records in a batch.
public sealed class NotificationService(INotificationRepository notifications, TimeProvider clock)
{
    public async Task StageAsync(Guid mosqueId, IReadOnlyList<EducationNotificationEvent> events, CancellationToken ct)
    {
        if (events.Count == 0) return;
        if (mosqueId == Guid.Empty || events.Any(e => e.StudentId == Guid.Empty || e.EntityId == Guid.Empty ||
                !Enum.IsDefined(e.Type)) || events.Select(e => (e.EntityId, e.Type)).Distinct().Count() != events.Count)
            throw new ArgumentException("Notification events must identify distinct valid source changes.", nameof(events));

        var studentIds = events.Select(e => e.StudentId).Distinct().ToArray();
        await notifications.LockStudentsAsync(studentIds, ct);
        if (!await notifications.StudentsBelongToMosqueAsync(mosqueId, studentIds, Now, ct))
            throw new InvalidOperationException("Notification students do not have current membership in the event mosque.");

        var recipients = await notifications.RecipientsAsync(mosqueId, studentIds, Now, ct);
        await notifications.LockRecipientsAsync(recipients.Select(r => r.UserId).Distinct().ToArray(), ct);
        // Re-read after waiting for user locks (logout/reset/deactivation may have committed).
        recipients = await notifications.RecipientsAsync(mosqueId, studentIds, Now, ct);
        var devices = await notifications.LockDevicesAsync(recipients.Select(r => r.UserId).Distinct().ToArray(), Now, ct);
        var byStudent = recipients.ToDictionary(r => r.StudentId);
        var byUser = devices.ToLookup(d => d.UserId);
        var now = Now;
        foreach (var change in events)
        {
            if (!byStudent.TryGetValue(change.StudentId, out var recipient)) continue;
            var content = NotificationContent.Create(change.Type, recipient.StudentName);
            var notification = new Notification
            {
                Id = Guid.NewGuid(), RecipientUserId = recipient.UserId, StudentId = change.StudentId,
                StudentGuardianId = recipient.LinkId, MosqueId = mosqueId, Type = change.Type,
                EntityId = change.EntityId, Title = content.Title, Body = content.Body, CreatedAt = now
            };
            notifications.Add(notification);
            foreach (var device in byUser[recipient.UserId])
                notifications.Add(new NotificationOutbox
                {
                    Id = Guid.NewGuid(), NotificationId = notification.Id, UserDeviceId = device.Id,
                    RecipientUserId = recipient.UserId, Status = OutboxStatus.Pending,
                    CreatedAt = now, NextAttemptAt = now
                });
        }
    }

    private DateTime Now => clock.GetUtcNow().UtcDateTime;
}
