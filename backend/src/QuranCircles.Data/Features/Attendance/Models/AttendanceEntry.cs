using QuranCircles.Data.Features.Education.Models;

namespace QuranCircles.Data.Features.Attendance.Models;

public sealed class AttendanceEntry
{
    public AttendanceRecord Record { get; init; } = null!;
    public CircleSession Session { get; init; } = null!;
    public EducationContextData Context { get; init; } = null!;
}
