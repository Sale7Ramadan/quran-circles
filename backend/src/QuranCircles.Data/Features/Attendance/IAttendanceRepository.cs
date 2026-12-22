using QuranCircles.Data.Features.Attendance.Models;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Education.Models;

namespace QuranCircles.Data.Features.Attendance;

public interface IAttendanceRepository
{
    Task<AttendanceCircleData?> CircleAsync(EducationReader reader, Guid mosqueId, Guid circleId, CancellationToken ct);
    Task<CircleSession?> SessionAsync(Guid circleId, DateOnly date, CancellationToken ct);
    Task<CircleSchedule?> ScheduleAsync(Guid circleId, short day, CancellationToken ct);
    Task<AttendanceAssignmentData?> AssignmentAsync(Guid circleId, Guid? assignmentId, DateTime instant, CancellationToken ct);
    Task<AttendancePage<AttendanceRosterEntry>> RosterAsync(EducationReader reader, Guid circleId, Guid assignmentId,
        DateTime instant, Guid? sessionId, IReadOnlyCollection<Guid>? students, int page, int size, CancellationToken ct);
    Task<AttendancePage<CircleSession>> SessionsAsync(EducationReader reader, AttendanceCircleData circle, AttendanceFilter filter, CancellationToken ct);
    Task<AttendanceCounts> CountsAsync(EducationReader reader, Guid? mosqueId, Guid? circleId, Guid? studentId, AttendanceFilter filter, CancellationToken ct);
    Task<AttendancePage<AttendanceEntry>> StudentRecordsAsync(EducationReader reader, Guid studentId, AttendanceFilter filter, CancellationToken ct);
    Task<Guid?> OwnStudentIdAsync(Guid userId, CancellationToken ct);
    Task<AttendanceEntry?> GetAsync(EducationReader reader, Guid mosqueId, Guid circleId, Guid id, CancellationToken ct);
    Task LockCircleAsync(Guid mosqueId, Guid circleId, CancellationToken ct);
    Task<AttendanceRecord?> LockRecordAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<AttendanceRecord>> LockRecordsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);
    void Add(CircleSession session);
    void Add(AttendanceRecord record);
}
