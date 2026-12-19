namespace QuranCircles.Data.Features.Circles;

public sealed record CirclePage(IReadOnlyList<Circle> Items, int TotalCount);
