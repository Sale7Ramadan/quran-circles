using QuranCircles.Data.Features.Notifications.Models;

namespace QuranCircles.Data.Features.Notifications;

public interface INotificationRepository
{
    Task LockStudentsAsync(Guid[] studentIds, CancellationToken ct);
    Task<bool> StudentsBelongToMosqueAsync(Guid mosqueId, Guid[] studentIds, DateTime now, CancellationToken ct);
    Task<List<NotificationRecipient>> RecipientsAsync(Guid mosqueId, Guid[] studentIds, DateTime now, CancellationToken ct);
    Task LockRecipientsAsync(Guid[] userIds, CancellationToken ct);
    Task<List<NotificationDevice>> LockDevicesAsync(Guid[] userIds, DateTime now, CancellationToken ct);
    void Add(Notification notification);
    void Add(NotificationOutbox task);
    Task CancelForLinkAsync(Guid linkId, DateTime now, CancellationToken ct);
}
