namespace QuranCircles.Data.Features.Attendance.Models;

public sealed record AttendanceAssignmentData(Guid Id, Guid TeacherUserId, string TeacherName,
    DateTime AssignedAt, DateTime? EndedAt, DateTime JoinedAt, DateTime? MembershipEndedAt, bool IsActive, bool IsTeacherRole);
