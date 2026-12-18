namespace QuranCircles.BS.Features.MosqueAdmins;

public sealed record MosqueAdminAssignmentListResponse(IReadOnlyList<MosqueAdminAssignmentDetails> Items,
    int Page, int PageSize, int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
