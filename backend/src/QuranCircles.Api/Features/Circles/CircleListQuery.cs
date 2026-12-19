using System.ComponentModel.DataAnnotations;

namespace QuranCircles.Api.Features.Circles;

public sealed class CircleListQuery
{
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 30;
    [MaxLength(150)] public string? Search { get; init; }
    public bool? IsActive { get; init; }
    [Range(1, 2)] public short? Gender { get; init; }
    public Guid? LevelId { get; init; }
    public Guid? TeacherId { get; init; }
    [Required, RegularExpression("name|createdAt")] public string SortBy { get; init; } = "createdAt";
    [Required, RegularExpression("asc|desc")] public string SortDirection { get; init; } = "desc";
}
