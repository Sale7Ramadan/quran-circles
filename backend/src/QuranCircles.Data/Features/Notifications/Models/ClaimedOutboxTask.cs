namespace QuranCircles.Data.Features.Notifications.Models;

public sealed record ClaimedOutboxTask(Guid Id, Guid NotificationId, Guid UserDeviceId, Guid RecipientUserId,
    Guid ClaimToken, int AttemptCount, DateTime CreatedAt, DateTime LeaseUntil);
