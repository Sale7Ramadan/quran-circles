namespace QuranCircles.Data.Features.Examinations;

public sealed class Examination
{
    public Guid Id { get; set; }
    public Guid StudentEnrollmentId { get; set; }
    public Guid CircleTeacherId { get; set; }
    public Guid CircleId { get; set; }
    public string Title { get; set; } = "";
    public DateTime ExaminationAt { get; set; }
    public ExaminationResult Result { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedByUserId { get; set; }
    public uint Version { get; set; }
}
