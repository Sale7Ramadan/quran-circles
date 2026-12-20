namespace QuranCircles.Data.Features.Enrollments.Models;

public sealed record EnrollmentRosterItem
{
    public Guid StudentId { get; init; }
    public Guid MembershipId { get; init; }
    public Guid EnrollmentId { get; init; }
    public string FullName { get; init; } = "";
    public short Gender { get; init; }
    public short BirthYear { get; init; }
    public string EducationLevelName { get; init; } = "";
    public bool IsAccountActive { get; init; }
    public DateTime EnrolledAt { get; init; }
}
