namespace QuranCircles.Data.Features.Enrollments.Models;

public sealed record EnrollmentPage(IReadOnlyList<EnrollmentEntry> Items, int TotalCount);
