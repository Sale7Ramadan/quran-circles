using System.Net;

namespace QuranCircles.Data.Features.Audit;

public sealed class AuditLog
{
    public long Id { get; set; }
    public required Guid UserId { get; init; }
    public Guid? MosqueId { get; init; }
    public required AuditAction Action { get; init; }
    public required string EntityType { get; init; }
    public required string EntityId { get; init; }
    public string? OldValues { get; init; }
    public string? NewValues { get; init; }
    public IPAddress? IpAddress { get; init; }
    public required DateTime CreatedAt { get; init; }
}
