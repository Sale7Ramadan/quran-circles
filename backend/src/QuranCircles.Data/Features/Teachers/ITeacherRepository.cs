using QuranCircles.Data.Features.Mosques.Models;
using QuranCircles.Data.Features.Teachers.Models;

namespace QuranCircles.Data.Features.Teachers;

public interface ITeacherRepository
{
    Task<TeacherPage> ListAsync(MosqueScope scope, Guid mosqueId, int page, int pageSize,
        string? search, bool? isActive, TeacherGender? gender, string sortBy, bool descending, CancellationToken ct);
    Task<TeacherEntry?> GetAsync(MosqueScope scope, Guid mosqueId, Guid teacherId, CancellationToken ct);
    Task<TeacherAccount?> GetByUserAsync(Guid userId, CancellationToken ct);
    Task<Teacher?> LockAsync(Guid teacherId, CancellationToken ct);
    Task<bool> HasMembershipAsync(Guid mosqueId, Guid teacherId, CancellationToken ct);
    Task<TeacherMembershipRecord?> GetMembershipAsync(MosqueScope scope, Guid mosqueId,
        Guid teacherId, Guid membershipId, CancellationToken ct);
    Task<IReadOnlyList<TeacherMosqueItem>> ListMosquesAsync(Guid userId, CancellationToken ct);
    Task<Guid?> ManagedAccountMosqueAsync(Guid actorId, Guid userId, CancellationToken ct);
    Task<bool> UsesPhotoAsync(string key, CancellationToken ct);
    void Add(Teacher teacher);
    void AddMembership(TeacherMosqueMembership membership);
    void EndMembership(TeacherMosqueMembership membership, Guid actorId, DateTime endedAt);
}
