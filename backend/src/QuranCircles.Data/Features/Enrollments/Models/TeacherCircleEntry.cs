namespace QuranCircles.Data.Features.Enrollments.Models;

public sealed record TeacherCircleEntry
{
    public Guid AssignmentId { get; init; }
    public Guid TeacherId { get; init; }
    public Guid TeacherUserId { get; init; }
    public Guid MembershipId { get; init; }
    public DateTime? MembershipEndedAt { get; init; }
    public Guid CircleId { get; init; }
    public string CircleName { get; init; } = "";
    public short Gender { get; init; }
    public Guid? LevelId { get; init; }
    public bool IsCircleActive { get; init; }
    public Guid MosqueId { get; init; }
    public string MosqueName { get; init; } = "";
    public bool IsMosqueActive { get; init; }
    public DateTime AssignedAt { get; init; }
    public DateTime? EndedAt { get; init; }
}
