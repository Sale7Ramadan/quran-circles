namespace QuranCircles.Data.Features.Enrollments.Models;

public sealed record TeacherSchedulePage(IReadOnlyList<TeacherScheduleEntry> Items, int TotalCount);
