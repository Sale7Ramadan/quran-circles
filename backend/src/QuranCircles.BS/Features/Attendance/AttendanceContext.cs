using QuranCircles.Data.Features.Attendance;
using QuranCircles.Data.Features.Attendance.Models;

namespace QuranCircles.BS.Features.Attendance;

internal sealed record AttendanceContext(AttendanceCircleData Circle, CircleSession? Session,
    AttendanceAssignmentData? Assignment, DateOnly Date, TimeOnly? Start, TimeOnly? End, DateTime? Instant);
