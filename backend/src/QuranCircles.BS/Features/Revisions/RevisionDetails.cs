namespace QuranCircles.BS.Features.Revisions;

public sealed record RevisionDetails(Guid Id, Guid StudentId, string StudentName, Guid MosqueId,
    Guid CircleId, string CircleName, Guid EnrollmentId, Guid AssignmentId, Guid TeacherId, string TeacherName,
    DateTime RevisionAt, short JuzNumber, short FromPage, short ToPage, int PageCount, short? Rating,
    string? RevisionText, string? Notes, DateTime CreatedAt,
    DateTime? UpdatedAt, bool IsClosed, uint Version);
