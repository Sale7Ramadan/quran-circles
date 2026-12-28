namespace QuranCircles.Data.Features.Library;

public sealed class EducationalContent
{
    public Guid Id { get; set; }
    public Guid CategoryId { get; set; }
    public EducationalCategory Category { get; set; } = null!;
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? CoverImagePath { get; set; }
    public bool IsPublished { get; set; }
    public Guid CreatedByUserId { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public uint Version { get; set; }
}
