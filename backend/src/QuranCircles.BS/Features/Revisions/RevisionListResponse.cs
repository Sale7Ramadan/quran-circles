namespace QuranCircles.BS.Features.Revisions;

public sealed record RevisionListResponse(IReadOnlyList<RevisionListItem> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
