using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Circles.Models;
using QuranCircles.Data.Features.Enrollments.Models;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.Enrollments;

public interface IEnrollmentRepository
{
    Task<bool> HasStudentMembershipAsync(MosqueScope scope, Guid mosqueId, Guid studentId, CancellationToken ct);
    Task<EnrollmentEntry?> GetAsync(MosqueScope scope, Guid mosqueId, Guid studentId, Guid id, CancellationToken ct);
    Task<EnrollmentEntry?> CurrentAsync(MosqueScope scope, Guid mosqueId, Guid studentId, CancellationToken ct);
    Task<EnrollmentPage> HistoryAsync(MosqueScope scope, Guid mosqueId, Guid studentId, int page, int pageSize, CancellationToken ct);
    Task<StudentEnrollment?> OpenForStudentAsync(Guid studentId, CancellationToken ct);
    Task<StudentEnrollment?> OpenForMembershipAsync(Guid membershipId, CancellationToken ct);
    Task<EnrollmentEntry?> OwnCurrentAsync(Guid userId, CancellationToken ct);
    Task<EnrollmentPage> OwnHistoryAsync(Guid userId, int page, int pageSize, CancellationToken ct);
    Task<CircleTeacherEntry?> OwnTeacherAsync(Guid userId, Guid circleId, CancellationToken ct);
    Task<IReadOnlyList<CircleSchedule>> OwnSchedulesAsync(Guid userId, Guid circleId, CancellationToken ct);
    void Add(StudentEnrollment enrollment);
    void End(StudentEnrollment enrollment, Guid actorId, DateTime endedAt);
}
