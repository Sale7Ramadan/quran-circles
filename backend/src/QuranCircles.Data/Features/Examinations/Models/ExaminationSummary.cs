namespace QuranCircles.Data.Features.Examinations.Models;

public sealed class ExaminationSummary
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
    public string Title { get; init; } = "";
    public DateTime ExaminationAt { get; init; }
    public ExaminationResult Result { get; init; }
    public int QuestionCount { get; init; }
    public decimal? ObtainedTotal { get; init; }
    public decimal? MaxTotal { get; init; }
    public DateTime? EnrollmentEndedAt { get; init; }
    public DateTime? AssignmentEndedAt { get; init; }
    public DateTime? MembershipEndedAt { get; init; }
    public DateTime? TeacherMembershipEndedAt { get; init; }
    public uint Version { get; init; }
}
