using QuranCircles.Data.Features.Notifications;

namespace QuranCircles.BS.Features.Notifications;

public sealed record EducationNotificationEvent(Guid StudentId, Guid EntityId, NotificationType Type);
