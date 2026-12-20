using QuranCircles.Data.Features.Enrollments.Models;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.Enrollments;

public interface ICircleReadRepository
{
    Task<bool> HasTeacherMembershipAsync(MosqueScope scope, Guid mosqueId, Guid teacherId, CancellationToken ct);
    Task<TeacherCirclePage> TeacherCirclesAsync(MosqueScope scope, Guid mosqueId, Guid teacherId,
        bool history, int page, int pageSize, CancellationToken ct);
    Task<TeacherCirclePage> OwnCirclesAsync(Guid userId, bool history, int page, int pageSize, CancellationToken ct);
    Task<TeacherSchedulePage> OwnSchedulesAsync(Guid userId, int page, int pageSize, CancellationToken ct);
    Task<bool> CanReadOwnCircleAsync(Guid userId, Guid circleId, CancellationToken ct);
    Task<EnrollmentRosterPage> OwnRosterAsync(Guid userId, Guid circleId, int page, int pageSize,
        string? search, CancellationToken ct);
    Task<EnrollmentRosterPage> RosterAsync(MosqueScope scope, Guid mosqueId, Guid circleId, int page,
        int pageSize, string? search, CancellationToken ct);
    Task<EnrollmentCounts> CountsAsync(MosqueScope scope, Guid mosqueId, Guid circleId, CancellationToken ct);
}
