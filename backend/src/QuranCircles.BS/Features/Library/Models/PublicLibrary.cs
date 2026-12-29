namespace QuranCircles.BS.Features.Library.Models;

public sealed record PublicCategory(Guid Id, string Name, string? Description, int DisplayOrder, bool HasImage);
public sealed record PublicContent(Guid Id, Guid CategoryId, string Title, string? Description, int DisplayOrder, bool HasCover);
public sealed record PublicSection(Guid Id, Guid ContentId, string Title, string? Body, int DisplayOrder, AttachmentDetails[] Attachments);
