namespace QuranCircles.Data.Features.Mosques;

public sealed record MosquePage(IReadOnlyList<MosqueListItem> Items, int TotalCount);
