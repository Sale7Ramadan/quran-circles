using System.ComponentModel.DataAnnotations;

namespace QuranCircles.Api.Features.Accounts;

public sealed class ChangePasswordRequest
{
    [Required, MaxLength(256)] public string CurrentPassword { get; init; } = "";
    [Required, MaxLength(256)] public string NewPassword { get; init; } = "";
}

public sealed class ResetPasswordRequest
{
    [Required, MaxLength(256)] public string NewPassword { get; init; } = "";
}
