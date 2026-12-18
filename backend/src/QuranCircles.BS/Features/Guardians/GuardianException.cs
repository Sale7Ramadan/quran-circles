namespace QuranCircles.BS.Features.Guardians;

public sealed class GuardianException(GuardianError error, string? safeTitle = null) : Exception
{
    public GuardianError Error { get; } = error;
    public string? SafeTitle { get; } = safeTitle;
}
