namespace QuranCircles.BS.Features.Homeworks;

public sealed record HomeworkDetails(Guid Id, Guid StudentId, string StudentName, Guid MosqueId,
    Guid CircleId, string CircleName, Guid EnrollmentId, Guid AssignmentId, Guid TeacherId, string TeacherName,
    short JuzNumber, short FromPage, short ToPage, int PageCount, string? Description, DateOnly? DueDate,
    DateTime CreatedAt, DateTime? UpdatedAt, bool IsClosed, uint Version);
