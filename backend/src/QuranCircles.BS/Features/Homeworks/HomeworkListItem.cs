namespace QuranCircles.BS.Features.Homeworks;

public sealed record HomeworkListItem(Guid Id, Guid StudentId, string StudentName, Guid MosqueId,
    Guid CircleId, string CircleName, Guid EnrollmentId, Guid AssignmentId, Guid TeacherId, string TeacherName,
    DateTime CreatedAt, DateOnly? DueDate, short JuzNumber, short FromPage, short ToPage, int PageCount, bool IsClosed, uint Version);
