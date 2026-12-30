namespace QuranCircles.Data.Features.Circles;

public sealed class CircleSuspensionPeriod
{
    public Guid Id { get; set; }
    public Guid CircleId { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
}
