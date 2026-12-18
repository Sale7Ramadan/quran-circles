namespace QuranCircles.BS.Features.Teachers;

public sealed class TeacherException(TeacherError error, string? safeTitle = null) : Exception
{
    public TeacherError Error { get; } = error;
    public string? SafeTitle { get; } = safeTitle;
}
