namespace QuranCircles.BS.Features.Teachers;

public sealed record TeacherListResponse(IReadOnlyList<TeacherDetails> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
