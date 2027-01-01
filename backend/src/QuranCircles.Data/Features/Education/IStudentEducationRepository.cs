using QuranCircles.Data.Features.Education.Models;

namespace QuranCircles.Data.Features.Education;

public interface IStudentEducationRepository
{
    Task<IReadOnlyList<ContactNumber>> ContactsAsync(EducationReader reader, Guid mosqueId, Guid studentId, CancellationToken ct);
    Task<Guid?> OwnStudentIdAsync(Guid userId, CancellationToken ct);
    Task<bool> HasReadContextAsync(EducationReader reader, Guid mosqueId, Guid studentId, CancellationToken ct);
    Task<IReadOnlyList<EducationSummaryCounts>> SummaryAsync(EducationReader reader, Guid? mosqueId, Guid studentId,
        EducationFilter filter, CancellationToken ct);
}
