namespace QuranCircles.BS.Features.Guardians;

public sealed record GuardianChildrenResponse(IReadOnlyList<GuardianChildDetails> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
