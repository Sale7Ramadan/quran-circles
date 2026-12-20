namespace QuranCircles.Data.Features.Circles.Models;

// The assignment joined with its teacher's current display name and account state.
public sealed record CircleTeacherEntry
{
    public required CircleTeacherAssignment Assignment { get; init; }
    public Guid TeacherId { get; init; }
    public string FullName { get; init; } = "";
    public bool IsAccountActive { get; init; }
}
