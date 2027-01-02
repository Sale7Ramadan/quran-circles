namespace QuranCircles.Data.Features.TeacherAttendance;

public sealed class TeacherCheckIn
{
    public Guid Id { get; set; }
    public Guid CircleId { get; set; }
    public Guid CircleTeacherId { get; set; }
    public Guid SubmittedByUserId { get; set; }
    public DateOnly Date { get; set; }
    public string LessonTopic { get; set; } = "";
    public DateTime SubmittedAt { get; set; }
}
