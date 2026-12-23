namespace QuranCircles.BS.Features.Examinations;

public sealed record ExaminationListResponse(IReadOnlyList<ExaminationListItem> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
