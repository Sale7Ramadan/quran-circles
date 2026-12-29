namespace QuranCircles.Data.Features.Library;

public enum AttachmentType : short { Image = 1, Audio = 2 }

public sealed class EducationalAttachment
{
    public Guid Id { get; set; }
    public Guid SectionId { get; set; }
    public Guid UploadId { get; set; }
    public byte[] OriginalSha256 { get; set; } = [];
    public AttachmentType FileType { get; set; }
    public string FilePath { get; set; } = "";
    public long FileSizeBytes { get; set; }
    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}
