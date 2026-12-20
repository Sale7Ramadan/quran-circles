namespace QuranCircles.Data.Features.Homeworks;

public sealed class HomeworkRecord
{
    public Guid Id { get; set; }
    public Guid StudentEnrollmentId { get; set; }
    public Guid CircleTeacherId { get; set; }
    public Guid CircleId { get; set; }
    public short JuzNumber { get; set; }
    public short FromPage { get; set; }
    public short ToPage { get; set; }
    public string? Description { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedByUserId { get; set; }
    public uint Version { get; set; }
}
