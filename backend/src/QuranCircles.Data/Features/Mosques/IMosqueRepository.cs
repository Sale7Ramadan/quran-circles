using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.Mosques;

public interface IMosqueRepository
{
    Task<MosquePage> ListAsync(MosqueScope scope, int page, int pageSize, string? search,
        bool? isActive, string sortBy, bool descending, CancellationToken ct);
    Task<Mosque?> GetAsync(MosqueScope scope, Guid id, CancellationToken ct);
    Task<Mosque?> LockAsync(MosqueScope scope, Guid id, CancellationToken ct);
    Task<bool> UsesLogoAsync(string key, CancellationToken ct);
    Task<string?> LearnerLogoAsync(Guid mosqueId, Guid userId, string role, CancellationToken ct);
    Task LockEducationCatalogScopeAsync(CancellationToken ct);
    Task<Guid?> SoleManagedMosqueAsync(Guid userId, CancellationToken ct);
    void Add(Mosque mosque);
    void ExpectVersion(Mosque mosque, uint version);
}
