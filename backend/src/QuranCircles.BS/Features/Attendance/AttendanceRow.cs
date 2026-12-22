namespace QuranCircles.BS.Features.Attendance;

public sealed record AttendanceRow(Guid StudentId, string StudentName, Guid EnrollmentId, Guid? RecordId,
    short? Status, string? Notes, uint? Version, bool IsClosed, bool CanWrite);
