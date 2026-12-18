namespace QuranCircles.BS.Features.Mosques;

public sealed record MosqueSummary(Guid Id, string Name, string? Address, string? PhoneNumber,
    bool IsActive, DateTime CreatedAt, uint Version);
