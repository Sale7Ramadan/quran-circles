namespace QuranCircles.BS.Features.Circles;

public sealed class CircleException(CircleError error, string? safeTitle = null) : Exception
{
    public CircleError Error { get; } = error;
    public string? SafeTitle { get; } = safeTitle;
}
