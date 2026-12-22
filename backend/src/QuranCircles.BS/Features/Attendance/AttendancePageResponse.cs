namespace QuranCircles.BS.Features.Attendance;

public sealed record AttendancePageResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
