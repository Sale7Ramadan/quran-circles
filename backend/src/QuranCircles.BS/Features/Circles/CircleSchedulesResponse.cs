namespace QuranCircles.BS.Features.Circles;

public sealed record CircleSchedulesResponse(uint Version, IReadOnlyList<CircleScheduleInput> Items);
