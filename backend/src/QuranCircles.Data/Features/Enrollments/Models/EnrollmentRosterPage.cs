namespace QuranCircles.Data.Features.Enrollments.Models;

public sealed record EnrollmentRosterPage(IReadOnlyList<EnrollmentRosterItem> Items, int TotalCount);
