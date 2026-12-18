namespace QuranCircles.BS.Features.Guardians;

public sealed record GuardianListResponse(IReadOnlyList<GuardianDetails> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
