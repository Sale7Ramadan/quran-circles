using QuranCircles.Data.Features.Circles;

namespace QuranCircles.Data.Features.TeacherAttendance;

public sealed record TeacherAttendanceAssignment(Guid Id, Guid CircleId, Guid TeacherId,
    string TeacherName, string CircleName, DateTime From, DateTime? Until);

public sealed record TeacherAttendanceScope(Guid MosqueId, Guid? TeacherId, DateOnly From, DateOnly Until,
    DateTime FromUtc, DateTime UntilUtc);

public sealed record TeacherAttendanceData(TeacherAttendanceAssignment[] Assignments, CircleSchedule[] Schedules,
    CircleSuspensionPeriod[] Suspensions, TeacherCheckIn[] Submissions);
