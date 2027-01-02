using QuranCircles.Data.Features.Education.Models;

namespace QuranCircles.Data.Features.TeacherAttendance;

public interface ITeacherAttendanceRepository
{
    Task<TeacherCheckIn?> FindAsync(Guid circleId, DateOnly date, CancellationToken ct);
    Task<TeacherAttendanceData?> ReportAsync(EducationReader actor, TeacherAttendanceScope scope, CancellationToken ct);
    void Add(TeacherCheckIn submission);
}
