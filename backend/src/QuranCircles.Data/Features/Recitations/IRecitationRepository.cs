using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Recitations.Models;

namespace QuranCircles.Data.Features.Recitations;

public interface IRecitationRepository
{
    Task<bool> HasReadContextAsync(EducationReader reader, Guid mosqueId, Guid studentId, CancellationToken ct);
    Task<Guid?> OwnStudentIdAsync(Guid userId, CancellationToken ct);
    Task<RecitationEntry?> GetAsync(EducationReader reader, Guid? mosqueId, Guid studentId, Guid id, bool includeDeleted, CancellationToken ct);
    Task<RecitationPage> ListAsync(EducationReader reader, Guid? mosqueId, Guid studentId, EducationFilter filter, CancellationToken ct);
    Task<RecitationRecord?> LockAsync(Guid id, CancellationToken ct);
    void Add(RecitationRecord record);
}
