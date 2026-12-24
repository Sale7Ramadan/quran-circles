using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Notifications;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Notifications;

public sealed class NotificationCleanupService(INotificationDispatchRepository dispatch, IUnitOfWork work,
    TimeProvider clock, IOptions<NotificationDispatchOptions> options, ILogger<NotificationCleanupService> logger)
{
    public async Task<int> CleanupAsync(CancellationToken ct)
    {
        var batch = Math.Clamp(options.Value.CleanupBatchSize, 1, 500);
        var total = 0;
        while (!ct.IsCancellationRequested)
        {
            var deleted = await work.ExecuteAsync(() => dispatch.CleanupExpiredAsync(Now, batch, ct), ct);
            total += deleted;
            if (deleted < batch) break;
        }
        if (total > 0) logger.LogInformation("Notification cleanup removed {Count} expired rows.", total);
        return total;
    }

    private DateTime Now => EducationTime.Microseconds(clock.GetUtcNow().UtcDateTime);
}
