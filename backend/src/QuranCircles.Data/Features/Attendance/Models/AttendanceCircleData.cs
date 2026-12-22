namespace QuranCircles.Data.Features.Attendance.Models;

public sealed record AttendanceCircleData(Guid Id, string Name, bool IsCircleActive, bool IsMosqueActive, bool ReaderIsCurrentTeacher);
