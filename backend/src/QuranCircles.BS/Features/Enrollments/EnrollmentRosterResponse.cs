namespace QuranCircles.BS.Features.Enrollments;

public sealed record EnrollmentRosterResponse(IReadOnlyList<EnrollmentRosterDetails> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
