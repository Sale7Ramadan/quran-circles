using QuranCircles.Data.Features.Education.Models;

namespace QuranCircles.Data.Features.Education;

public interface IEducationContextRepository
{
    Task<EducationContextData?> CurrentAsync(Guid mosqueId, Guid studentId, CancellationToken ct);
    Task LockAsync(Guid mosqueId, Guid studentId, Guid circleId, CancellationToken ct);
}
