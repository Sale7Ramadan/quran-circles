namespace QuranCircles.BS.Features.Enrollments;

public sealed record EnrollmentRosterDetails(Guid StudentId, Guid MembershipId, Guid EnrollmentId, string FullName,
    short Gender, short BirthYear, string EducationLevelName, bool IsAccountActive, DateTime EnrolledAt);
