namespace QuranCircles.Data.Features.Recitations.Models;

// Joined relationship data; eligibility and closure rules belong to BS.
public sealed class RecitationContextData
{
    public Guid StudentId { get; init; }
    public Guid StudentUserId { get; init; }
    public string StudentName { get; init; } = "";
    public bool IsStudentActive { get; init; }
    public bool IsStudentRole { get; init; }
    public Guid MembershipId { get; init; }
    public short MembershipStatus { get; init; }
    public DateTime StudentJoinedAt { get; init; }
    public DateTime? MembershipEndedAt { get; init; }
    public Guid EnrollmentId { get; init; }
    public DateTime EnrolledAt { get; init; }
    public DateTime? EnrollmentEndedAt { get; init; }
    public Guid MosqueId { get; init; }
    public bool IsMosqueActive { get; init; }
    public Guid CircleId { get; init; }
    public string CircleName { get; init; } = "";
    public bool IsCircleActive { get; init; }
    public Guid AssignmentId { get; init; }
    public DateTime AssignedAt { get; init; }
    public DateTime? AssignmentEndedAt { get; init; }
    public DateTime TeacherJoinedAt { get; init; }
    public DateTime? TeacherMembershipEndedAt { get; init; }
    public Guid TeacherId { get; init; }
    public Guid TeacherUserId { get; init; }
    public string TeacherName { get; init; } = "";
    public bool IsTeacherActive { get; init; }
    public bool IsTeacherRole { get; init; }
}
