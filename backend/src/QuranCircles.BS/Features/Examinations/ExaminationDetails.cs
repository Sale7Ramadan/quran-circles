namespace QuranCircles.BS.Features.Examinations;

public sealed record ExaminationDetails(Guid Id, Guid StudentId, string StudentName, Guid MosqueId,
    Guid CircleId, string CircleName, Guid EnrollmentId, Guid AssignmentId, Guid TeacherId, string TeacherName,
    string Title, DateTime ExaminationAt, short Result, string? Notes, decimal? Percentage,
    IReadOnlyList<ExaminationQuestionDetails> Questions, DateTime CreatedAt, DateTime? UpdatedAt,
    bool IsClosed, uint Version);
