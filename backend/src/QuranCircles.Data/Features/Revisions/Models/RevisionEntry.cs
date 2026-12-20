using QuranCircles.Data.Features.Education.Models;

namespace QuranCircles.Data.Features.Revisions.Models;

public sealed class RevisionEntry
{
    public required RevisionRecord Record { get; init; }
    public required EducationContextData Context { get; init; }
}
