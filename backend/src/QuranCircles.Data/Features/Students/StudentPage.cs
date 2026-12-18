namespace QuranCircles.Data.Features.Students;

public sealed record StudentPage(IReadOnlyList<StudentEntry> Items, int TotalCount);
