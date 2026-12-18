namespace QuranCircles.Data.Features.MosqueAdmins;

public sealed record MosqueAdminAccountPage(IReadOnlyList<MosqueAdminAccount> Items, int TotalCount);
