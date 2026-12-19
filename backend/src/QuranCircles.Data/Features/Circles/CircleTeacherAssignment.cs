namespace QuranCircles.Data.Features.Circles;

public sealed class CircleTeacherAssignment
{
    public Guid Id { get; set; }
    public Guid CircleId { get; set; }
    public Guid TeacherMosqueId { get; set; }
    public Guid MosqueId { get; set; }
    public DateTime AssignedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public Guid AssignedByUserId { get; set; }
    public uint Version { get; set; }
}
