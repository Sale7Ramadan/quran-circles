namespace QuranCircles.BS.Features.Students;

public sealed class StudentException(StudentError error, string? safeTitle = null, string? field = null) : Exception
{
    public StudentError Error { get; } = error;
    public string? SafeTitle { get; } = safeTitle;
    public string? Field { get; } = field;
}
