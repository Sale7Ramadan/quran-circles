namespace QuranCircles.BS.Features.Notifications;

public interface IFcmSender
{
    bool IsConfigured { get; }
    Task<FcmSendResult> SendAsync(string firebaseInstallationId, Guid notificationId, TimeSpan ttl, CancellationToken ct);
}
