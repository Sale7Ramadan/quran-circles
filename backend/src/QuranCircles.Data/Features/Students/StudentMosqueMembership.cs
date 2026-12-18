namespace QuranCircles.Data.Features.Students;

public sealed class StudentMosqueMembership
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid MosqueId { get; set; }
    public StudentMembershipStatus Status { get; set; }
    public DateTime JoinedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
    public uint Version { get; set; }
}
