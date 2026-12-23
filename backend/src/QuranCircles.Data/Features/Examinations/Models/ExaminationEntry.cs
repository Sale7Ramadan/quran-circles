using QuranCircles.Data.Features.Education.Models;

namespace QuranCircles.Data.Features.Examinations.Models;

public sealed class ExaminationEntry
{
    public required Examination Record { get; init; }
    public required EducationContextData Context { get; init; }
    public required IReadOnlyList<ExaminationQuestion> Questions { get; init; }
}
