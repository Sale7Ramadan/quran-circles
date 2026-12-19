namespace QuranCircles.Data.Features.Notifications;

public interface IUserDeviceRepository
{
    Task DisableForSessionsAsync(Guid userId, Guid? only, Guid? except, DateTime now, CancellationToken ct);
}
