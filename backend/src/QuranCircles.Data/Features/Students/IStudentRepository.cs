using QuranCircles.Data.Features.Mosques.Models;
using QuranCircles.Data.Features.Students.Models;

namespace QuranCircles.Data.Features.Students;

public interface IStudentRepository
{
    Task<StudentPage> ListAsync(MosqueScope scope, Guid mosqueId, int page, int pageSize,
        string? search, bool? isActive, StudentGender? gender, int? educationLevelId, Guid? circleId, Guid? levelId,
        StudentMembershipStatus? status, string? country, bool unenrolledOnly, string sortBy, bool descending, CancellationToken ct);
    Task<StudentEntry?> GetAsync(MosqueScope scope, Guid mosqueId, Guid studentId, CancellationToken ct);
    Task<StudentEntry?> GetOwnAsync(Guid userId, CancellationToken ct);
    Task<Student?> LockAsync(Guid studentId, CancellationToken ct);
    Task<StudentMembershipRecord?> GetMembershipAsync(MosqueScope scope, Guid mosqueId, Guid studentId,
        Guid membershipId, CancellationToken ct);
    Task<bool> HasActiveMembershipAsync(Guid studentId, CancellationToken ct);
    Task<Guid?> LatestMembershipIdAsync(Guid studentId, CancellationToken ct);
    Task<Guid?> ManagedAccountMosqueAsync(Guid actorId, Guid userId, CancellationToken ct);
    void Add(Student student);
    void AddMembership(StudentMosqueMembership membership);
    void EndMembership(StudentMosqueMembership membership, DateTime endedAt);
}
