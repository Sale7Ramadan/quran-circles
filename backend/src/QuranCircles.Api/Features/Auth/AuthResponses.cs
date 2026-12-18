namespace QuranCircles.Api.Features.Auth;

public sealed record MeResponse(Guid UserId, string UserName, string Role, Guid SessionId, string Scope);
public sealed record CsrfResponse(string Token);

public sealed class TokenResponse
{
    public required string AccessToken { get; init; }
    public required DateTime ExpiresAt { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? RefreshToken { get; init; }
}
