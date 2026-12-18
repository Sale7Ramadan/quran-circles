namespace QuranCircles.Data.Features.MosqueAdmins;

public sealed class MosqueAdminAssignment
{
    public Guid Id { get; set; }
    public required Guid MosqueId { get; set; }
    public required Guid UserId { get; set; }
    public required DateTime AssignedAt { get; set; }
    public required Guid AssignedByUserId { get; set; }
    public DateTime? EndedAt { get; set; }
}
