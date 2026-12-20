namespace QuranCircles.Data.Features.Homeworks.Models;

public sealed record HomeworkPage(IReadOnlyList<HomeworkSummary> Items, int TotalCount);
