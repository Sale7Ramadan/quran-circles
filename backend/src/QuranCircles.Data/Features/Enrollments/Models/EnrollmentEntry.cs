namespace QuranCircles.Data.Features.Enrollments.Models;

// Scoped enrollment joined with only the circle/mosque metadata needed by its readers.
public sealed record EnrollmentEntry
{
    public required StudentEnrollment Enrollment { get; init; }
    public Guid StudentId { get; init; }
    public Guid StudentUserId { get; init; }
    public string CircleName { get; init; } = "";
    public bool IsCircleActive { get; init; }
    public string MosqueName { get; init; } = "";
    public bool IsMosqueActive { get; init; }
}
