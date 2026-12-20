namespace QuranCircles.Data.Features.Recitations;

public sealed class RecitationEntry
{
    public required RecitationRecord Record { get; init; }
    public required RecitationContext Context { get; init; }
}
