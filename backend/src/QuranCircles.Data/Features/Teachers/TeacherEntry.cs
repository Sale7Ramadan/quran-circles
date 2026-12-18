namespace QuranCircles.Data.Features.Teachers;

public sealed record TeacherEntry
{
    public required TeacherAccount Account { get; init; }
    public Guid MembershipId { get; init; }
    public DateTime JoinedAt { get; init; }
}
