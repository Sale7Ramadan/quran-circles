using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Notifications;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Notifications;

public sealed class NotificationDispatchService(INotificationDispatchRepository dispatch, IFcmSender fcm,
    IUnitOfWork work, TimeProvider clock, IOptions<NotificationDispatchOptions> options, ILogger<NotificationDispatchService> logger)
{
    public async Task<TimeSpan> ProcessOnceAsync(CancellationToken ct)
    {
        var settings = options.Value;
        try
        {
            await dispatch.FailExpiredAsync(Now, settings.MaxAttempts, TimeSpan.FromMinutes(settings.MaxDispatchAgeMinutes), ct);
            var leaseUntil = Now.AddSeconds(settings.LeaseSeconds);
            var claimed = await work.ExecuteAsync(() => dispatch.ClaimDueAsync(Now, leaseUntil, ct), ct);
            if (claimed == null) return TimeSpan.FromSeconds(settings.PollingIntervalSeconds);

            var target = await dispatch.LoadTargetAsync(claimed.Id, claimed.ClaimToken, Now, ct);
            if (target == null) return TimeSpan.Zero;
            if (!target.DeviceActive || !target.SessionLive || !target.RecipientEligible ||
                string.IsNullOrWhiteSpace(target.FirebaseInstallationId))
            {
                await work.ExecuteAsync(() => dispatch.CompleteAsync(claimed.Id, claimed.ClaimToken, OutboxStatus.Cancelled,
                    Now, "EligibilityEnded", null, ct), ct);
                logger.LogInformation("Outbox {TaskId} cancelled after eligibility check.", claimed.Id);
                return TimeSpan.Zero;
            }

            if (!fcm.IsConfigured)
            {
                await work.ExecuteAsync(() => dispatch.ReleaseAsync(claimed.Id, claimed.ClaimToken, Now, ct), ct);
                logger.LogWarning("FCM is not configured. Outbox {TaskId} remains pending.", claimed.Id);
                return TimeSpan.FromSeconds(settings.ConfigurationErrorDelaySeconds);
            }

            var remainingAge = claimed.CreatedAt.AddMinutes(settings.MaxDispatchAgeMinutes) - Now;
            var remainingLease = claimed.LeaseUntil - Now;
            if (remainingAge <= TimeSpan.Zero || remainingLease <= TimeSpan.FromSeconds(settings.FcmTimeoutSeconds))
            {
                await work.ExecuteAsync(() => dispatch.CompleteAsync(claimed.Id, claimed.ClaimToken, OutboxStatus.Failed,
                    Now, "DispatchExpired", null, ct), ct);
                return TimeSpan.Zero;
            }

            var incremented = await work.ExecuteAsync(() => dispatch.IncrementAttemptAsync(claimed.Id, claimed.ClaimToken, Now, ct), ct);
            if (!incremented) return TimeSpan.Zero;

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(settings.FcmTimeoutSeconds));
            FcmSendResult result;
            try
            {
                result = await fcm.SendAsync(target.FirebaseInstallationId, claimed.NotificationId, remainingAge, timeout.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                result = new(FcmSendOutcome.Transient, "Timeout", null);
            }

            return await ApplyResultAsync(claimed, target, result, settings, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError("Outbox dispatch failed with {ExceptionType}.", ex.GetType().Name);
            return TimeSpan.FromSeconds(settings.DatabaseErrorDelaySeconds);
        }
    }

    private async Task<TimeSpan> ApplyResultAsync(Data.Features.Notifications.Models.ClaimedOutboxTask claimed,
        Data.Features.Notifications.Models.OutboxDispatchTarget target, FcmSendResult result,
        NotificationDispatchOptions settings, CancellationToken ct)
    {
        switch (result.Outcome)
        {
            case FcmSendOutcome.Accepted:
                await work.ExecuteAsync(() => dispatch.CompleteAsync(claimed.Id, claimed.ClaimToken, OutboxStatus.Accepted,
                    Now, null, null, ct), ct);
                logger.LogInformation("Outbox {TaskId} accepted by FCM.", claimed.Id);
                return TimeSpan.Zero;
            case FcmSendOutcome.Unregistered:
                await work.ExecuteAsync(async () =>
                {
                    await dispatch.CompleteAsync(claimed.Id, claimed.ClaimToken, OutboxStatus.Failed, Now, "Unregistered", null, ct);
                    await dispatch.DisableInvalidDeviceAsync(target.UserDeviceId, target.SessionId, target.FirebaseInstallationId!, Now, ct);
                    return true;
                }, ct);
                logger.LogInformation("Outbox {TaskId} failed because the device registration is invalid.", claimed.Id);
                return TimeSpan.Zero;
            case FcmSendOutcome.Permanent:
                await work.ExecuteAsync(() => dispatch.CompleteAsync(claimed.Id, claimed.ClaimToken, OutboxStatus.Failed,
                    Now, result.ErrorCode ?? "Permanent", null, ct), ct);
                logger.LogWarning("Outbox {TaskId} failed permanently with {ErrorCode}.", claimed.Id, result.ErrorCode);
                return TimeSpan.Zero;
            case FcmSendOutcome.Configuration:
                await work.ExecuteAsync(() => dispatch.CompleteAsync(claimed.Id, claimed.ClaimToken, OutboxStatus.Failed,
                    Now, "Configuration", null, ct), ct);
                logger.LogError("Outbox {TaskId} failed because FCM credentials were rejected.", claimed.Id);
                return TimeSpan.FromSeconds(settings.ConfigurationErrorDelaySeconds);
            default:
                var attempts = claimed.AttemptCount + 1;
                if (attempts >= settings.MaxAttempts || claimed.CreatedAt.AddMinutes(settings.MaxDispatchAgeMinutes) <= Now)
                {
                    await work.ExecuteAsync(() => dispatch.CompleteAsync(claimed.Id, claimed.ClaimToken, OutboxStatus.Failed,
                        Now, result.ErrorCode ?? "Transient", null, ct), ct);
                    return TimeSpan.Zero;
                }
                var delay = RetryDelay(attempts, settings, result.RetryAfter);
                var next = Now.Add(delay);
                if (next >= claimed.CreatedAt.AddMinutes(settings.MaxDispatchAgeMinutes))
                {
                    await work.ExecuteAsync(() => dispatch.CompleteAsync(claimed.Id, claimed.ClaimToken, OutboxStatus.Failed,
                        Now, "DispatchExpired", null, ct), ct);
                    return TimeSpan.Zero;
                }
                await work.ExecuteAsync(() => dispatch.CompleteAsync(claimed.Id, claimed.ClaimToken, OutboxStatus.Pending,
                    Now, result.ErrorCode ?? "Transient", next, ct), ct);
                logger.LogInformation("Outbox {TaskId} scheduled for retry.", claimed.Id);
                return result.ErrorCode == "QuotaExceeded"
                    ? TimeSpan.FromSeconds(Math.Max(60, (int)(result.RetryAfter?.TotalSeconds ?? 60)))
                    : TimeSpan.Zero;
        }
    }

    private static TimeSpan RetryDelay(int attempts, NotificationDispatchOptions settings, TimeSpan? retryAfter)
    {
        var exponent = Math.Max(0, attempts - 1);
        var baseSeconds = settings.InitialRetryDelaySeconds * Math.Pow(settings.RetryMultiplier, exponent);
        var jitter = baseSeconds * (Random.Shared.NextDouble() * 0.2);
        var delay = TimeSpan.FromSeconds(baseSeconds + jitter);
        return retryAfter > delay ? retryAfter.Value : delay;
    }

    private DateTime Now => EducationTime.Microseconds(clock.GetUtcNow().UtcDateTime);
}
