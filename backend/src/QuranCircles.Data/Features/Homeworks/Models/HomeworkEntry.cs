using QuranCircles.Data.Features.Education.Models;

namespace QuranCircles.Data.Features.Homeworks.Models;

public sealed class HomeworkEntry
{
    public required HomeworkRecord Record { get; init; }
    public required EducationContextData Context { get; init; }
}
