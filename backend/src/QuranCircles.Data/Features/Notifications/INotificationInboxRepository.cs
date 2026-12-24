using QuranCircles.Data.Features.Notifications.Models;

namespace QuranCircles.Data.Features.Notifications;

public interface INotificationInboxRepository
{
    Task<NotificationInboxPage> ListAsync(Guid recipientUserId, DateTime now, NotificationInboxFilter filter, CancellationToken ct);
    Task<int> UnreadCountAsync(Guid recipientUserId, DateTime now, CancellationToken ct);
    Task<Notification?> GetAsync(Guid recipientUserId, Guid id, DateTime now, CancellationToken ct);
    Task<Notification?> LockAsync(Guid recipientUserId, Guid id, DateTime now, CancellationToken ct);
    Task<int> MarkAllReadAsync(Guid recipientUserId, DateTime now, CancellationToken ct);
}
