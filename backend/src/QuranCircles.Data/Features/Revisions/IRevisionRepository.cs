using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Revisions.Models;

namespace QuranCircles.Data.Features.Revisions;

public interface IRevisionRepository
{
    Task<bool> HasReadContextAsync(EducationReader reader, Guid mosqueId, Guid studentId, CancellationToken ct);
    Task<Guid?> OwnStudentIdAsync(Guid userId, CancellationToken ct);
    Task<RevisionEntry?> GetAsync(EducationReader reader, Guid? mosqueId, Guid studentId, Guid id, bool includeDeleted, CancellationToken ct);
    Task<RevisionPage> ListAsync(EducationReader reader, Guid? mosqueId, Guid studentId, EducationFilter filter, CancellationToken ct);
    Task<RevisionRecord?> LockAsync(Guid id, CancellationToken ct);
    void Add(RevisionRecord record);
}
