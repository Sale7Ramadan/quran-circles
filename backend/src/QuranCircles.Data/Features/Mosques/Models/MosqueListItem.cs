namespace QuranCircles.Data.Features.Mosques.Models;

public sealed record MosqueListItem(Guid Id, string Name, string? Address, string? PhoneNumber,
    bool IsActive, DateTime CreatedAt, uint Version);
