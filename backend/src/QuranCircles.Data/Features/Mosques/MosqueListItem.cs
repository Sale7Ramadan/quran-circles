namespace QuranCircles.Data.Features.Mosques;

public sealed record MosqueListItem(Guid Id, string Name, string? Address, string? PhoneNumber,
    bool IsActive, DateTime CreatedAt, uint Version);
