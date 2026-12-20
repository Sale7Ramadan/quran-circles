namespace QuranCircles.Data.Features.MosqueAdmins.Models;

public sealed record MosqueAdminAccountPage(IReadOnlyList<MosqueAdminAccount> Items, int TotalCount);
