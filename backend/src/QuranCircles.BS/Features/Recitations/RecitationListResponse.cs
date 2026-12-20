namespace QuranCircles.BS.Features.Recitations;

public sealed record RecitationListResponse(IReadOnlyList<RecitationListItem> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
