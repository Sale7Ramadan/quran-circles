using System.Net;

namespace QuranCircles.BS.Features.Accounts;

public interface ICurrentUser
{
    CurrentSession Session { get; }
}

public sealed record CurrentSession(Guid UserId, string UserName, string Role, Guid SessionId, bool IsAndroid);

public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public static bool IsKnown(string? role) =>
        role is SuperAdmin or "MosqueAdmin" or "Teacher" or "Guardian" or "Student";
}

public enum AccountError
{
    Unauthorized, Forbidden, Missing, Conflict, PasswordRejected, PasswordCheckUnavailable
}

public sealed class AccountException(AccountError error, string? message = null) : Exception(message)
{
    public AccountError Error { get; } = error;
    public string? SafeTitle { get; } = message;
}

public sealed record ClientInfo(bool IsAndroid, string? DeviceName, string? UserAgent, IPAddress? Address);

public sealed class LoginResult
{
    public required Guid UserId { get; init; }
    public required Guid SessionId { get; init; }
    public required string RefreshToken { get; init; }
    public required DateTime RefreshExpiresAt { get; init; }
}

public sealed record SessionInfo(Guid Id, string Platform, string? DeviceName, DateTime CreatedAt,
    DateTime LastUsedAt, DateTime ExpiresAt, bool IsCurrent);
