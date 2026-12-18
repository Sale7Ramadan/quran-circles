using System.ComponentModel.DataAnnotations;

namespace QuranCircles.Api.Features.Accounts;

public sealed class LoginRequest
{
    [Required, MaxLength(50)] public string UserName { get; init; } = "";
    [Required, MaxLength(256)] public string Password { get; init; } = "";
    [MaxLength(200)] public string? DeviceName { get; init; }
}

public sealed class RefreshRequest
{
    [MaxLength(64)] public string? RefreshToken { get; init; }
}

public sealed class ChangePasswordRequest
{
    [Required, MaxLength(256)] public string CurrentPassword { get; init; } = "";
    [Required, MaxLength(256)] public string NewPassword { get; init; } = "";
}

public sealed class ResetPasswordRequest
{
    [Required, MaxLength(256)] public string NewPassword { get; init; } = "";
}

public sealed record MeResponse(Guid UserId, string UserName, string Role, Guid SessionId, string Scope);
public sealed record CsrfResponse(string Token);

public sealed class TokenResponse
{
    public required string AccessToken { get; init; }
    public required DateTime ExpiresAt { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? RefreshToken { get; init; }
}
