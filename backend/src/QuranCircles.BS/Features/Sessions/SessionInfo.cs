namespace QuranCircles.BS.Features.Sessions;

public sealed record SessionInfo(Guid Id, string Platform, string? DeviceName, DateTime CreatedAt,
    DateTime LastUsedAt, DateTime ExpiresAt, bool IsCurrent);
