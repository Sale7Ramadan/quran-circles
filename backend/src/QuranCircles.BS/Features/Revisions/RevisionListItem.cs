namespace QuranCircles.BS.Features.Revisions;

public sealed record RevisionListItem(Guid Id, Guid StudentId, string StudentName, Guid MosqueId,
    Guid CircleId, string CircleName, Guid EnrollmentId, Guid AssignmentId, Guid TeacherId, string TeacherName,
    DateTime RevisionAt, short JuzNumber, short FromPage, short ToPage, int PageCount, short? Rating, bool IsClosed, uint Version);
