namespace QuranCircles.Data.Features.Mosques.Models;

public sealed record MosquePage(IReadOnlyList<MosqueListItem> Items, int TotalCount);
