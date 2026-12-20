namespace QuranCircles.Data.Features.MosqueAdmins.Models;

public sealed record MosqueAdminAssignmentPage(IReadOnlyList<MosqueAdminAssignmentItem> Items, int TotalCount);
