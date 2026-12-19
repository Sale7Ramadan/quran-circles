namespace QuranCircles.Data.Features.Enrollments;

public sealed record EnrollmentPage(IReadOnlyList<EnrollmentEntry> Items, int TotalCount);
