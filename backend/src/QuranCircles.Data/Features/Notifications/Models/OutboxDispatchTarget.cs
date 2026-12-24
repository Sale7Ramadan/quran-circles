namespace QuranCircles.Data.Features.Notifications.Models;

public sealed record OutboxDispatchTarget(Guid TaskId, Guid NotificationId, Guid UserDeviceId, Guid RecipientUserId,
    Guid SessionId, string? FirebaseInstallationId, bool DeviceActive, bool SessionLive, bool RecipientEligible,
    DateTime CreatedAt);
