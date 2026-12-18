namespace QuranCircles.BS.Features.Mosques;

public sealed record MosqueListResponse(IReadOnlyList<MosqueSummary> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
