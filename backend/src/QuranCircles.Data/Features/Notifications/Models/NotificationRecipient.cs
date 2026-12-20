namespace QuranCircles.Data.Features.Notifications.Models;

public sealed record NotificationRecipient(Guid StudentId, string StudentName, Guid LinkId, Guid UserId);
