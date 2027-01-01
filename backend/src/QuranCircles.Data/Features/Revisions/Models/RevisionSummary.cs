namespace QuranCircles.Data.Features.Revisions.Models;

public sealed class RevisionSummary
{
    public Guid Id { get; init; }
    public Guid StudentId { get; init; }
    public string StudentName { get; init; } = "";
    public Guid MosqueId { get; init; }
    public Guid CircleId { get; init; }
    public string CircleName { get; init; } = "";
    public Guid EnrollmentId { get; init; }
    public Guid AssignmentId { get; init; }
    public Guid TeacherId { get; init; }
    public string TeacherName { get; init; } = "";
    public DateTime RevisionAt { get; init; }
    public short JuzNumber { get; init; }
    public short FromPage { get; init; }
    public short ToPage { get; init; }
    public short? Rating { get; init; }
    public DateTime? EnrollmentEndedAt { get; init; }
    public DateTime? AssignmentEndedAt { get; init; }
    public DateTime? MembershipEndedAt { get; init; }
    public DateTime? TeacherMembershipEndedAt { get; init; }
    public uint Version { get; init; }
}
