namespace QuranCircles.BS.Features.Recitations;

public sealed record RecitationDetails(Guid Id, Guid StudentId, string StudentName, Guid MosqueId,
    Guid CircleId, string CircleName, Guid EnrollmentId, Guid AssignmentId, Guid TeacherId, string TeacherName,
    DateTime RecitationAt, short JuzNumber, short FromPage, short ToPage, int PageCount, short? Rating,
    string? MemorizationText, string? RecitationText, string? Notes, DateTime CreatedAt,
    DateTime? UpdatedAt, bool IsClosed, uint Version);
