namespace QuranCircles.Data.Features.Notifications.Models;

public sealed record NotificationInboxPage(IReadOnlyList<Notification> Items, int TotalCount);
