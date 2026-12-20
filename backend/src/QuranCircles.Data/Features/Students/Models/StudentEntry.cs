namespace QuranCircles.Data.Features.Students.Models;

public sealed record StudentEntry
{
    public required StudentAccount Account { get; init; }
    public Guid MembershipId { get; init; }
    public Guid MosqueId { get; init; }
    public StudentMembershipStatus Status { get; init; }
    public DateTime JoinedAt { get; init; }
    public DateTime? EndedAt { get; init; }
}
