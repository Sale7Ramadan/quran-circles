namespace QuranCircles.BS.Features.Library.Models;

public sealed record CategoryDetails(Guid Id, string Name, string? Description, int DisplayOrder,
    bool IsActive, uint Version);

public sealed record ContentDetails(Guid Id, Guid CategoryId, string Title, string? Description,
    int DisplayOrder, bool IsPublished, uint Version);

public sealed record SectionDetails(Guid Id, Guid ContentId, string Title, string? Body,
    int DisplayOrder, uint Version);
