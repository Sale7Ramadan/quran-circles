namespace QuranCircles.BS.Features.Examinations;

public sealed record ExaminationListItem(Guid Id, Guid StudentId, string StudentName, Guid MosqueId,
    Guid CircleId, string CircleName, Guid EnrollmentId, Guid AssignmentId, Guid TeacherId, string TeacherName,
    string Title, DateTime ExaminationAt, short Result, int QuestionCount, decimal? Percentage,
    bool IsClosed, uint Version);
