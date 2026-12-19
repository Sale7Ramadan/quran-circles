namespace QuranCircles.Data.Features.Notifications;

public sealed record NotificationRecipient(Guid StudentId, string StudentName, Guid LinkId, Guid UserId);
