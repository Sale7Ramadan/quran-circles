using System.ComponentModel.DataAnnotations;

namespace QuranCircles.Api.Features.Students;

public sealed class StudentListQuery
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
    [Range(1, int.MaxValue)]
    public int? EducationLevelId { get; init; }
    public Guid? CircleId { get; init; }
    public bool UnenrolledOnly { get; init; }
    public Guid? LevelId { get; init; }
    [Range(1, 2)]
    public short? Status { get; init; }
    [MaxLength(100)]
    public string? Country { get; init; }
    [Required, RegularExpression("fullName|createdAt")]
    public string SortBy { get; init; } = "createdAt";
    [Required, RegularExpression("asc|desc")]
    public string SortDirection { get; init; } = "desc";
}
