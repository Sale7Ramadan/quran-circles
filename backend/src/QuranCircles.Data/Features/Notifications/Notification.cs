namespace QuranCircles.Data.Features.Notifications;

public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid RecipientUserId { get; set; }
    public Guid? StudentId { get; set; }
    public Guid? StudentGuardianId { get; set; }
    public Guid? MosqueId { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public Guid? EntityId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
}
