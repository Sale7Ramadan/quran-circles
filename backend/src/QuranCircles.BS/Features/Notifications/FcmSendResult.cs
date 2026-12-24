namespace QuranCircles.BS.Features.Notifications;

public enum FcmSendOutcome { Accepted, Transient, Permanent, Unregistered, Configuration }

public sealed record FcmSendResult(FcmSendOutcome Outcome, string? ErrorCode, TimeSpan? RetryAfter);
