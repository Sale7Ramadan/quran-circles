namespace QuranCircles.BS.Features.Attendance;

public sealed record AttendanceRecordDetails(Guid Id, Guid StudentId, Guid MosqueId, Guid CircleId, string CircleName,
    Guid EnrollmentId, Guid AssignmentId, string TeacherName, DateOnly Date, TimeOnly StartTime, TimeOnly EndTime,
    short Status, string? Notes, bool IsClosed, uint Version);
