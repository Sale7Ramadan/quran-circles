using System.ComponentModel.DataAnnotations;

namespace QuranCircles.Api.Features.MosqueAdmins;

public sealed class MosqueAdminListQuery
{
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;
    [Range(1, 100)]
    public int PageSize { get; init; } = 30;
    [MaxLength(50)]
    public string? Search { get; init; }
    public bool? IsActive { get; init; }
    [Required, RegularExpression("userName|createdAt")]
    public string SortBy { get; init; } = "createdAt";
    [Required, RegularExpression("asc|desc")]
    public string SortDirection { get; init; } = "desc";
}
