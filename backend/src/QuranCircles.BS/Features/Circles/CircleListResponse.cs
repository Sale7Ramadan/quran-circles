namespace QuranCircles.BS.Features.Circles;

public sealed record CircleListResponse(IReadOnlyList<CircleDetails> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
