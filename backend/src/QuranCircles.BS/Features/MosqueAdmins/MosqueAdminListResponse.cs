namespace QuranCircles.BS.Features.MosqueAdmins;

public sealed record MosqueAdminListResponse(IReadOnlyList<MosqueAdminDetails> Items, int Page,
    int PageSize, int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
