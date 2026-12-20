namespace QuranCircles.BS.Features.Homeworks;

public sealed record HomeworkListResponse(IReadOnlyList<HomeworkListItem> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
