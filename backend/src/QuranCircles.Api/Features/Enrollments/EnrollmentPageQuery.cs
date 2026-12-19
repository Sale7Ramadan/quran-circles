using System.ComponentModel.DataAnnotations;

namespace QuranCircles.Api.Features.Enrollments;

public sealed class EnrollmentPageQuery
{
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 30;
}
