using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Examinations.Models;

namespace QuranCircles.Data.Features.Examinations;

public interface IExaminationRepository
{
    Task<bool> HasReadContextAsync(EducationReader reader, Guid mosqueId, Guid studentId, CancellationToken ct);
    Task<Guid?> OwnStudentIdAsync(Guid userId, CancellationToken ct);
    Task<ExaminationEntry?> GetAsync(EducationReader reader, Guid? mosqueId, Guid studentId, Guid id, bool includeDeleted, CancellationToken ct);
    Task<ExaminationPage> ListAsync(EducationReader reader, Guid? mosqueId, Guid studentId, ExaminationFilter filter, CancellationToken ct);
    Task<Examination?> LockAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<ExaminationQuestion>> QuestionsAsync(Guid examinationId, CancellationToken ct);
    void Add(Examination record);
    void Add(ExaminationQuestion question);
    void Remove(IReadOnlyList<ExaminationQuestion> questions);
}
