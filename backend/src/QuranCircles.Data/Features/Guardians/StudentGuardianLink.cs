namespace QuranCircles.Data.Features.Guardians;

public sealed class StudentGuardianLink
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid GuardianId { get; set; }
    public DateTime LinkedAt { get; set; }
    public Guid LinkedByUserId { get; set; }
    public DateTime? EndedAt { get; set; }
    public uint Version { get; set; }
}
