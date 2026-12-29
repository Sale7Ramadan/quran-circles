namespace QuranCircles.BS.Features.Library.Models;

public sealed record AttachmentDetails(Guid Id, Guid SectionId, string FileType, long FileSizeBytes, int DisplayOrder);
public sealed record UploadResult(AttachmentDetails Attachment, bool Created, uint SectionVersion);
public sealed record MediaFile(Stream Stream, string ContentType);
