using QuranCircles.Data.Features.Guardians.Models;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.Guardians;

public interface IGuardianRepository
{
    Task<GuardianPage> ListAsync(MosqueScope scope, Guid mosqueId, int page, int pageSize,
        string? search, bool? isActive, string sortBy, bool descending, CancellationToken ct);
    Task<GuardianAccount?> GetAsync(MosqueScope scope, Guid mosqueId, Guid guardianId, CancellationToken ct);
    Task<GuardianAccount?> GetByUserAsync(Guid userId, CancellationToken ct);
    Task<Guardian?> LockAsync(Guid guardianId, CancellationToken ct);
    Task<Guid?> UserIdAsync(Guid guardianId, CancellationToken ct);
    Task<Guid?> ManagedAccountMosqueAsync(Guid actorId, Guid userId, CancellationToken ct);
    Task<GuardianChildPage> ChildrenAsync(MosqueScope scope, Guid mosqueId, Guid guardianId,
        int page, int pageSize, CancellationToken ct);
    Task<GuardianChildPage> OwnChildrenAsync(Guid userId, int page, int pageSize, CancellationToken ct);
    Task<GuardianChild?> OwnChildAsync(Guid userId, Guid studentId, CancellationToken ct);
    Task<StudentGuardianLink?> CurrentLinkAsync(Guid studentId, CancellationToken ct);
    Task<StudentGuardianLink?> LinkAsync(Guid studentId, Guid linkId, CancellationToken ct);
    void Add(Guardian guardian);
    void AddLink(StudentGuardianLink link);
    void EndLink(StudentGuardianLink link, DateTime endedAt);
}
