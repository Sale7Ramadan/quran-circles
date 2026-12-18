namespace QuranCircles.BS.Features.EducationLevels;

public sealed class EducationLevelException(EducationLevelError error, string? safeTitle = null) : Exception
{
    public EducationLevelError Error { get; } = error;
    public string? SafeTitle { get; } = safeTitle;
}
