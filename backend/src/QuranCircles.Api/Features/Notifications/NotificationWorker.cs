using Microsoft.Extensions.Options;
using QuranCircles.BS.Features.Notifications;

namespace QuranCircles.Api.Features.Notifications;

internal sealed class NotificationWorker(IServiceScopeFactory scopes, IOptions<NotificationDispatchOptions> options,
    ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var nextCleanup = DateTime.MinValue;
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = TimeSpan.FromSeconds(options.Value.PollingIntervalSeconds);
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                if (DateTime.UtcNow >= nextCleanup)
                {
                    await scope.ServiceProvider.GetRequiredService<NotificationCleanupService>().CleanupAsync(stoppingToken);
                    nextCleanup = DateTime.UtcNow.AddHours(Math.Max(1, options.Value.CleanupIntervalHours));
                }

                delay = await scope.ServiceProvider.GetRequiredService<NotificationDispatchService>()
                    .ProcessOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError("Notification worker cycle failed with {ExceptionType}.", ex.GetType().Name);
                delay = TimeSpan.FromSeconds(options.Value.DatabaseErrorDelaySeconds);
            }

            if (delay > TimeSpan.Zero)
                await Task.Delay(delay, stoppingToken);
        }
    }
}
