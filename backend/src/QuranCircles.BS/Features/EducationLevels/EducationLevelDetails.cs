namespace QuranCircles.BS.Features.EducationLevels;

public sealed record EducationLevelDetails(int Id, string Name, int DisplayOrder, bool IsActive,
    DateTime CreatedAt, DateTime? UpdatedAt, uint Version);
