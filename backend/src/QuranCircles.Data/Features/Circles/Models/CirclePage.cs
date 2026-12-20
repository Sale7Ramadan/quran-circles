namespace QuranCircles.Data.Features.Circles.Models;

public sealed record CirclePage(IReadOnlyList<Circle> Items, int TotalCount);
