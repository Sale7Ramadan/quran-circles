using QuranCircles.Data.Features.Education.Models;

namespace QuranCircles.Data.Features.Recitations.Models;

public sealed class RecitationEntry
{
    public required RecitationRecord Record { get; init; }
    public required EducationContextData Context { get; init; }
}
