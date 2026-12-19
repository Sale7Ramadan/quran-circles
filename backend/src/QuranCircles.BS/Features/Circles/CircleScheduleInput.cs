namespace QuranCircles.BS.Features.Circles;

public sealed record CircleScheduleInput(short DayOfWeek, TimeOnly StartTime, TimeOnly EndTime);
