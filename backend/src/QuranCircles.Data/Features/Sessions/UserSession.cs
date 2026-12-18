using System.Net;

namespace QuranCircles.Data.Features.Sessions;

public sealed class UserSession
{
    public Guid Id { get; set; }
    public required Guid UserId { get; set; }
    public string? DeviceName { get; set; }
    public required SessionPlatform Platform { get; set; }
    public IPAddress? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public required DateTime CreatedAt { get; set; }
    public required DateTime ExpiresAt { get; set; }
    public required DateTime LastUsedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevocationReason { get; set; }
}
