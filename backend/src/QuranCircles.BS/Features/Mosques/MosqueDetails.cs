namespace QuranCircles.BS.Features.Mosques;

public sealed record MosqueDetails(Guid Id, string Name, string? Description, string? Address,
    string? PhoneNumber, bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt, uint Version, bool HasLogo);
