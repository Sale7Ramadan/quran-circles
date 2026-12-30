using QuranCircles.Data.Features.Circles.Models;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.Circles;

public interface ICircleRepository
{
    Task<CirclePage> ListAsync(MosqueScope scope, Guid mosqueId, int page, int pageSize, string? search,
        bool? isActive, CircleGender? gender, Guid? levelId, Guid? teacherId, string sortBy, bool descending, CancellationToken ct);
    Task<Circle?> GetAsync(MosqueScope scope, Guid mosqueId, Guid id, CancellationToken ct);
    Task<Circle?> LockAsync(MosqueScope scope, Guid mosqueId, Guid id, CancellationToken ct);
    Task<bool> HasTeacherHistoryAsync(Guid circleId, CancellationToken ct);
    Task<CircleTeacherAssignment?> CurrentAssignmentAsync(Guid circleId, CancellationToken ct);
    Task<CircleTeacherEntry?> CurrentTeacherAsync(MosqueScope scope, Guid mosqueId, Guid circleId, CancellationToken ct);
    Task<CircleTeacherPage> TeacherHistoryAsync(MosqueScope scope, Guid mosqueId, Guid circleId,
        int page, int pageSize, CancellationToken ct);
    Task<IReadOnlyList<CircleSchedule>> SchedulesAsync(MosqueScope scope, Guid mosqueId, Guid circleId,
        bool tracked, CancellationToken ct);
    Task<IReadOnlyList<Circle>> LockForMembershipAsync(Guid mosqueId, Guid membershipId, CancellationToken ct);
    Task<IReadOnlyList<CircleTeacherAssignment>> AssignmentsForMembershipAsync(Guid membershipId, CancellationToken ct);
    Task<IReadOnlyList<Circle>> LockForTeacherUserAsync(Guid userId, Guid? mosqueId, CancellationToken ct);
    void Add(Circle circle);
    void Touch(Circle circle);
    void Remove(Circle circle);
    void AddAssignment(CircleTeacherAssignment assignment);
    void AddSchedule(CircleSchedule schedule);
    Task RemoveDraftSchedulesAsync(Guid circleId, CancellationToken ct);
    void AddSuspension(CircleSuspensionPeriod period);
    Task<CircleSuspensionPeriod?> OpenSuspensionAsync(Guid circleId, CancellationToken ct);
}
