using QuranCircles.Data.Features.Education.Models;

namespace QuranCircles.Data.Features.Attendance.Models;

public sealed class AttendanceRosterEntry
{
    public EducationContextData Context { get; init; } = null!;
    public AttendanceRecord? Record { get; init; }
}
