namespace QuranCircles.BS.Features.Enrollments;

public sealed class EnrollmentException(EnrollmentError error, string? safeTitle = null) : Exception
{
    public EnrollmentError Error { get; } = error;
    public string? SafeTitle { get; } = safeTitle;
}
