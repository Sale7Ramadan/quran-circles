namespace QuranCircles.Data.Features.Teachers;

public sealed class TeacherMosqueMembership
{
    public Guid Id { get; set; }
    public Guid TeacherId { get; set; }
    public Guid MosqueId { get; set; }
    public DateTime JoinedAt { get; set; }
    public Guid JoinedByUserId { get; set; }
    public DateTime? EndedAt { get; set; }
    public Guid? EndedByUserId { get; set; }
    public uint Version { get; set; }
}
