namespace QuranCircles.BS.Features.Notifications;

public sealed record NotificationInboxItem(Guid Id, string Type, string Title, string Body, Guid? StudentId,
    Guid? MosqueId, Guid? EntityId, DateTime CreatedAt, DateTime? ReadAt);
