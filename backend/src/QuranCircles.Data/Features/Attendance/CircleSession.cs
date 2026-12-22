namespace QuranCircles.Data.Features.Attendance;

public sealed class CircleSession
{
    public Guid Id { get; set; }
    public Guid CircleId { get; set; }
    public Guid CircleTeacherId { get; set; }
    public DateOnly SessionDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedByUserId { get; set; }
}
