using System.ComponentModel.DataAnnotations;

namespace QuranCircles.Api.Features.Recitations;

public sealed class RecitationPageQuery
{
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 30;
    public Guid? EnrollmentId { get; init; }
    [MaxLength(40)] public string? FromDate { get; init; }
    [MaxLength(40)] public string? ToDate { get; init; }
}
