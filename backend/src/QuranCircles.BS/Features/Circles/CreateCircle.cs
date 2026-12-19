namespace QuranCircles.BS.Features.Circles;

public sealed record CreateCircle(string Name, string? Description, short Gender, Guid? LevelId,
    Guid? TeacherId, IReadOnlyList<CircleScheduleInput> Schedules);
