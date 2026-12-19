namespace QuranCircles.Data.Features.Enrollments;

public sealed record TeacherSchedulePage(IReadOnlyList<TeacherScheduleEntry> Items, int TotalCount);
