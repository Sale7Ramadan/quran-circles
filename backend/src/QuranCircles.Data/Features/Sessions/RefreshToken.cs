namespace QuranCircles.Data.Features.Sessions;

public sealed class RefreshToken
{
    public Guid Id { get; set; }
    public required Guid SessionId { get; set; }
    public required string TokenHash { get; set; }
    public required DateTime CreatedAt { get; set; }
    public required DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public Guid? ReplacedByTokenId { get; set; }
}
