namespace QuranCircles.BS.Features.Enrollments;

public sealed record EnrollmentListResponse(IReadOnlyList<EnrollmentDetails> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
