namespace QuranCircles.Data.Features.Enrollments.Models;

public sealed record TeacherScheduleEntry
{
    public Guid CircleId { get; init; }
    public string CircleName { get; init; } = "";
    public Guid MosqueId { get; init; }
    public string MosqueName { get; init; } = "";
    public bool IsCircleActive { get; init; }
    public short DayOfWeek { get; init; }
    public TimeOnly StartTime { get; init; }
    public TimeOnly EndTime { get; init; }
}
