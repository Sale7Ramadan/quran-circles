namespace QuranCircles.BS.Features.Guardians;

public sealed record GuardianDetails(Guid Id, Guid UserId, string UserName, string FullName,
    string? PhoneNumber, bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt, string? Version);
