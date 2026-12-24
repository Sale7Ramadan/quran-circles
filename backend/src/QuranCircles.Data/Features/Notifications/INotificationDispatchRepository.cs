using QuranCircles.Data.Features.Notifications.Models;

namespace QuranCircles.Data.Features.Notifications;

public interface INotificationDispatchRepository
{
    Task FailExpiredAsync(DateTime now, int maxAttempts, TimeSpan maxAge, CancellationToken ct);
    Task<ClaimedOutboxTask?> ClaimDueAsync(DateTime now, DateTime leaseUntil, CancellationToken ct);
    Task<OutboxDispatchTarget?> LoadTargetAsync(Guid taskId, Guid claimToken, DateTime now, CancellationToken ct);
    Task<bool> IncrementAttemptAsync(Guid taskId, Guid claimToken, DateTime now, CancellationToken ct);
    Task<bool> CompleteAsync(Guid taskId, Guid claimToken, OutboxStatus status, DateTime now, string? lastError,
        DateTime? nextAttemptAt, CancellationToken ct);
    Task<bool> ReleaseAsync(Guid taskId, Guid claimToken, DateTime nextAttemptAt, CancellationToken ct);
    Task DisableInvalidDeviceAsync(Guid deviceId, Guid sessionId, string fid, DateTime now, CancellationToken ct);
    Task<int> CleanupExpiredAsync(DateTime now, int batchSize, CancellationToken ct);
}
