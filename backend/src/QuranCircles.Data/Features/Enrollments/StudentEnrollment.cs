namespace QuranCircles.Data.Features.Enrollments;

public sealed class StudentEnrollment
{
    public Guid Id { get; set; }
    public Guid StudentMosqueId { get; set; }
    public Guid CircleId { get; set; }
    public Guid MosqueId { get; set; }
    public DateTime EnrolledAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public Guid EnrolledByUserId { get; set; }
    public Guid? EndedByUserId { get; set; }
    public uint Version { get; set; }
}
