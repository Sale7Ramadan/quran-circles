namespace QuranCircles.BS.Features.Attendance;

public sealed record AttendanceSessionDetails(Guid Id, Guid CircleId, Guid AssignmentId, DateOnly SessionDate,
    TimeOnly StartTime, TimeOnly EndTime, DateTime CreatedAt);
