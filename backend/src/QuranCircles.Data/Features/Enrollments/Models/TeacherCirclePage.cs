namespace QuranCircles.Data.Features.Enrollments.Models;

public sealed record TeacherCirclePage(IReadOnlyList<TeacherCircleEntry> Items, int TotalCount);
