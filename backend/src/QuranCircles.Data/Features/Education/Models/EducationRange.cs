namespace QuranCircles.Data.Features.Education.Models;

internal sealed class EducationRange
{
    public short Kind { get; init; }
    public Guid EnrollmentId { get; init; }
    public DateTime OccurredAt { get; init; }
    public short FromPage { get; init; }
    public short ToPage { get; init; }
}
