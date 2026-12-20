namespace QuranCircles.Data.Features.Teachers.Models;

public sealed record TeacherPage(IReadOnlyList<TeacherEntry> Items, int TotalCount);
