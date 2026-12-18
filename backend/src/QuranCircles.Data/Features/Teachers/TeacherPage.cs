namespace QuranCircles.Data.Features.Teachers;

public sealed record TeacherPage(IReadOnlyList<TeacherEntry> Items, int TotalCount);
