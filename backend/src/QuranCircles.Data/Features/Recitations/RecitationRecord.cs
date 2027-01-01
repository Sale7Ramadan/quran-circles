namespace QuranCircles.Data.Features.Recitations;

public sealed class RecitationRecord
{
    public Guid Id { get; set; }
    public Guid StudentEnrollmentId { get; set; }
    public Guid CircleTeacherId { get; set; }
    public Guid CircleId { get; set; }
    public DateTime RecitationAt { get; set; }
    public short JuzNumber { get; set; }
    public short FromPage { get; set; }
    public short ToPage { get; set; }
    // Null is reserved for records created before ratings were introduced.
    public short? Rating { get; set; }
    public string? MemorizationText { get; set; }
    public string? RecitationText { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedByUserId { get; set; }
    public uint Version { get; set; }
}
