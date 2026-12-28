namespace QuranCircles.Data.Features.Library.Models;

public sealed record ContentFilter(Guid? CategoryId, string? Search, int Page, int PageSize);
