using System.ComponentModel.DataAnnotations;

namespace QuranCircles.Api.Features.Auth;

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
