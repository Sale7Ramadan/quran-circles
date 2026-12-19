namespace QuranCircles.Data.Features.CircleLevels;

public sealed class CircleLevel
{
    public Guid Id { get; set; }
    public Guid MosqueId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public uint Version { get; set; }
}
