namespace QuranCircles.Data.Features.Notifications;

public enum OutboxStatus : short
{
    Pending = 1,
    Processing = 2,
    Accepted = 3,
    Failed = 4,
    Cancelled = 5
}
