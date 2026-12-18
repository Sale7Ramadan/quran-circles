namespace QuranCircles.BS.Features.Auth;

public sealed class LoginResult
{
    public required Guid UserId { get; init; }
    public required Guid SessionId { get; init; }
    public required string RefreshToken { get; init; }
    public required DateTime RefreshExpiresAt { get; init; }
}
