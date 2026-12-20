namespace QuranCircles.Data.Features.Students.Models;

public sealed record StudentPage(IReadOnlyList<StudentEntry> Items, int TotalCount);
