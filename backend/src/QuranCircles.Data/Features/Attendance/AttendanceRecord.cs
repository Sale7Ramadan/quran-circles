namespace QuranCircles.Data.Features.Attendance;

public sealed class AttendanceRecord
{
    public Guid Id { get; set; }
    public Guid CircleSessionId { get; set; }
    public Guid StudentEnrollmentId { get; set; }
    public Guid CircleId { get; set; }
    public AttendanceStatus Status { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedByUserId { get; set; }
    public uint Version { get; set; }
}
