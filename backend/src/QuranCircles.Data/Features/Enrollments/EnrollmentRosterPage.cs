namespace QuranCircles.Data.Features.Enrollments;

public sealed record EnrollmentRosterPage(IReadOnlyList<EnrollmentRosterItem> Items, int TotalCount);
