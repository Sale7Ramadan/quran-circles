using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Homeworks.Models;

namespace QuranCircles.Data.Features.Homeworks;

public interface IHomeworkRepository
{
    Task<bool> HasReadContextAsync(EducationReader reader, Guid mosqueId, Guid studentId, CancellationToken ct);
    Task<Guid?> OwnStudentIdAsync(Guid userId, CancellationToken ct);
    Task<HomeworkEntry?> GetAsync(EducationReader reader, Guid? mosqueId, Guid studentId, Guid id, bool includeDeleted, CancellationToken ct);
    Task<HomeworkPage> ListAsync(EducationReader reader, Guid? mosqueId, Guid studentId, EducationFilter filter, CancellationToken ct);
    Task<HomeworkRecord?> LockAsync(Guid id, CancellationToken ct);
    void Add(HomeworkRecord record);
}
