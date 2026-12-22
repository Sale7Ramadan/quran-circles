namespace QuranCircles.Data.Features.Attendance.Models;

public sealed record AttendancePage<T>(IReadOnlyList<T> Items, int TotalCount);
