namespace QuranCircles.BS.Features.CircleLevels;

public sealed record CircleLevelDetails(Guid Id, Guid MosqueId, string Name, string? Description,
    int DisplayOrder, bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt, uint Version);
