namespace QuranCircles.Data.Features.Notifications.Models;

// No registration identifier leaves the selection query.
public sealed class NotificationDevice
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
}
