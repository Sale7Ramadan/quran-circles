namespace QuranCircles.BS.Features.Enrollments;

public sealed record CircleEnrollmentSummary(Guid CircleId, int CurrentEnrollmentCount, int EndedEnrollmentCount);
