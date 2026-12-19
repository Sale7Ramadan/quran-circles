namespace QuranCircles.Data.Features.Circles;

public sealed class Circle
{
    public Guid Id { get; set; }
    public Guid MosqueId { get; set; }
    public Guid? LevelId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public CircleGender Gender { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public uint Version { get; set; }
}
