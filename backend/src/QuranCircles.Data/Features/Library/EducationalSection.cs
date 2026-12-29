namespace QuranCircles.Data.Features.Library;

public sealed class EducationalSection
{
    public Guid Id { get; set; }
    public List<EducationalAttachment> Attachments { get; } = [];
    public Guid ContentId { get; set; }
    public string Title { get; set; } = "";
    public string? Body { get; set; }
    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public uint Version { get; set; }
}
