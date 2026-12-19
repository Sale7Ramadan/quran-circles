namespace QuranCircles.Data.Features.Enrollments;

public sealed record TeacherCirclePage(IReadOnlyList<TeacherCircleEntry> Items, int TotalCount);
