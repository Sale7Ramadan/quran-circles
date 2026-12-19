namespace QuranCircles.BS.Features.Enrollments;

public sealed record TeacherCircleListResponse(IReadOnlyList<TeacherCircleDetails> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
