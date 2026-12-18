namespace QuranCircles.BS.Features.Students;

public sealed record StudentListResponse(IReadOnlyList<StudentDetails> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
