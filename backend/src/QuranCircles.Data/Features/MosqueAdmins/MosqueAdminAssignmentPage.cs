namespace QuranCircles.Data.Features.MosqueAdmins;

public sealed record MosqueAdminAssignmentPage(IReadOnlyList<MosqueAdminAssignmentItem> Items, int TotalCount);
