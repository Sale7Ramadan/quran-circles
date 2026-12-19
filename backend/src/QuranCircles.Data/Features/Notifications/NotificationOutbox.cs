namespace QuranCircles.Data.Features.Notifications;

public sealed class NotificationOutbox
{
    public Guid Id { get; set; }
    public Guid NotificationId { get; set; }
    public Guid UserDeviceId { get; set; }
    public Guid RecipientUserId { get; set; }
    public OutboxStatus Status { get; set; }
    public int AttemptCount { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public DateTime? LeaseUntil { get; set; }
    public Guid? ClaimToken { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? LastError { get; set; }
    public DateTime CreatedAt { get; set; }
}
