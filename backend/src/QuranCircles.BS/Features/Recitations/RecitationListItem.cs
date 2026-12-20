namespace QuranCircles.BS.Features.Recitations;

public sealed record RecitationListItem(Guid Id, Guid StudentId, string StudentName, Guid MosqueId,
    Guid CircleId, string CircleName, Guid EnrollmentId, Guid AssignmentId, Guid TeacherId, string TeacherName,
    DateTime RecitationAt, short JuzNumber, short FromPage, short ToPage, int PageCount, bool IsClosed, uint Version);
