using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.CircleLevels;

public interface ICircleLevelRepository
{
    Task<IReadOnlyList<CircleLevel>> ListAsync(MosqueScope scope, Guid mosqueId, bool? isActive, CancellationToken ct);
    Task<CircleLevel?> GetAsync(MosqueScope scope, Guid mosqueId, Guid id, CancellationToken ct);
    Task<CircleLevel?> LockAsync(MosqueScope scope, Guid mosqueId, Guid id, CancellationToken ct);
    void Add(CircleLevel level);
    void Remove(CircleLevel level);
}
