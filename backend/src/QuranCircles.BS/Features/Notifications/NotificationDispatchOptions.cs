namespace QuranCircles.BS.Features.Notifications;

public sealed class NotificationDispatchOptions
{
    public int PollingIntervalSeconds { get; set; } = 10;
    public int LeaseSeconds { get; set; } = 60;
    public int FcmTimeoutSeconds { get; set; } = 15;
    public int MaxAttempts { get; set; } = 5;
    public int InitialRetryDelaySeconds { get; set; } = 60;
    public int RetryMultiplier { get; set; } = 2;
    public int MaxDispatchAgeMinutes { get; set; } = 60;
    public int ConfigurationErrorDelaySeconds { get; set; } = 300;
    public int DatabaseErrorDelaySeconds { get; set; } = 10;
    public int CleanupIntervalHours { get; set; } = 24;
    public int CleanupBatchSize { get; set; } = 500;
}
