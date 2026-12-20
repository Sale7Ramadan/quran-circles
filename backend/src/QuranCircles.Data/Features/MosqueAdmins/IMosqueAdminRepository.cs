using QuranCircles.Data.Features.MosqueAdmins.Models;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.MosqueAdmins;

public interface IMosqueAdminRepository
{
    Task<MosqueAdminAccountPage> ListAccountsAsync(int page, int pageSize, string? search, bool? isActive,
        string sortBy, bool descending, CancellationToken ct);
    Task<MosqueAdminAccount?> GetAccountAsync(Guid userId, CancellationToken ct);
    Task<MosqueAdminAssignmentPage> ListAssignmentsAsync(MosqueScope scope, Guid mosqueId,
        int page, int pageSize, CancellationToken ct);
    Task<MosqueAdminAssignment?> GetAssignmentAsync(Guid mosqueId, Guid assignmentId, CancellationToken ct);
    Task<bool> HasActiveAssignmentAsync(Guid mosqueId, Guid userId, CancellationToken ct);
    void Add(MosqueAdminAssignment assignment);
    void End(MosqueAdminAssignment assignment, DateTime endedAt);
}
