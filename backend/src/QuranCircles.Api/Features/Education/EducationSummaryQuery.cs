using System.ComponentModel.DataAnnotations;

namespace QuranCircles.Api.Features.Education;

public sealed class EducationSummaryQuery
{
    public Guid? EnrollmentId { get; init; }
    [MaxLength(40)] public string? FromDate { get; init; }
    [MaxLength(40)] public string? ToDate { get; init; }
}
