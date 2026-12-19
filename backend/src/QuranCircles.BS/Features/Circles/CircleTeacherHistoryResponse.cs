namespace QuranCircles.BS.Features.Circles;

public sealed record CircleTeacherHistoryResponse(IReadOnlyList<CircleTeacherDetails> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
