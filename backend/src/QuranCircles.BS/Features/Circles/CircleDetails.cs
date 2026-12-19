namespace QuranCircles.BS.Features.Circles;

public sealed record CircleDetails(Guid Id, Guid MosqueId, string Name, string? Description, short Gender,
    Guid? LevelId, bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt, uint Version);
