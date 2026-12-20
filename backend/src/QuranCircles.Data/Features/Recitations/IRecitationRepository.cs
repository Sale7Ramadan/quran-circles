using QuranCircles.Data.Features.Recitations.Models;

namespace QuranCircles.Data.Features.Recitations;

public interface IRecitationRepository
{
    Task<bool> HasReadContextAsync(RecitationReader reader, Guid mosqueId, Guid studentId, CancellationToken ct);
    Task<Guid?> OwnStudentIdAsync(Guid userId, CancellationToken ct);
    Task<RecitationContextData?> CurrentContextAsync(Guid mosqueId, Guid studentId, CancellationToken ct);
    Task<RecitationEntry?> GetAsync(RecitationReader reader, Guid? mosqueId, Guid studentId, Guid id, bool includeDeleted, CancellationToken ct);
    Task<RecitationPage> ListAsync(RecitationReader reader, Guid? mosqueId, Guid studentId, RecitationFilter filter, CancellationToken ct);
    Task LockRootsAsync(Guid mosqueId, Guid studentId, Guid circleId, CancellationToken ct);
    Task<RecitationRecord?> LockAsync(Guid id, CancellationToken ct);
    void Add(RecitationRecord record);
}
