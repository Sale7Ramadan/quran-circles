namespace QuranCircles.BS.Features.Enrollments;

public sealed record TeacherScheduleListResponse(IReadOnlyList<TeacherScheduleDetails> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
