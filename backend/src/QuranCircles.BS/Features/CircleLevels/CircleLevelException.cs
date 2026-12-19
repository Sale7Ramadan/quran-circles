namespace QuranCircles.BS.Features.CircleLevels;

public sealed class CircleLevelException(CircleLevelError error, string? safeTitle = null) : Exception
{
    public CircleLevelError Error { get; } = error;
    public string? SafeTitle { get; } = safeTitle;
}
