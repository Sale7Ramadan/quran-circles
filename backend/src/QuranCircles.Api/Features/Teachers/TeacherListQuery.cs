using System.ComponentModel.DataAnnotations;

namespace QuranCircles.Api.Features.Teachers;

public sealed class TeacherListQuery
{
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;
    [Range(1, 100)]
    public int PageSize { get; init; } = 30;
    [MaxLength(200)]
    public string? Search { get; init; }
    public bool? IsActive { get; init; }
    [Range(1, 2)]
    public short? Gender { get; init; }
    [Required, RegularExpression("fullName|createdAt")]
    public string SortBy { get; init; } = "createdAt";
    [Required, RegularExpression("asc|desc")]
    public string SortDirection { get; init; } = "desc";
}
