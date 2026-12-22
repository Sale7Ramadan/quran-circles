namespace QuranCircles.BS.Features.Attendance;

public sealed record AttendanceBoard(Guid CircleId, string CircleName, DateOnly Date, string TimeZoneId,
    AttendanceSessionDetails? Session, string? TeacherName, Guid? AssignmentId, TimeOnly? StartTime, TimeOnly? EndTime,
    bool CanWrite, string? WriteBlockedReason, AttendancePageResponse<AttendanceRow> Students);
