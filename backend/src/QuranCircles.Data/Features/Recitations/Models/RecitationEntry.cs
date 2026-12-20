namespace QuranCircles.Data.Features.Recitations.Models;

public sealed class RecitationEntry
{
    public required RecitationRecord Record { get; init; }
    public required RecitationContextData Context { get; init; }
}
