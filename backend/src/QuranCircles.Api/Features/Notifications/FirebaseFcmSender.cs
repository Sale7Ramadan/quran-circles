using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using QuranCircles.BS.Features.Notifications;

namespace QuranCircles.Api.Features.Notifications;

internal sealed class FirebaseFcmSender : IFcmSender
{
    public FirebaseFcmSender(IConfiguration configuration, ILogger<FirebaseFcmSender> logger)
    {
        var json = configuration["Firebase:CredentialsJson"];
        if (string.IsNullOrWhiteSpace(json))
        {
            logger.LogWarning("Firebase credentials are not configured. Push dispatch will wait.");
            return;
        }

        try
        {
            if (FirebaseApp.DefaultInstance == null)
            {
                var credential = CredentialFactory.FromJson<ServiceAccountCredential>(json).ToGoogleCredential();
                FirebaseApp.Create(new AppOptions { Credential = credential });
            }
            IsConfigured = FirebaseApp.DefaultInstance != null;
        }
        catch (Exception ex)
        {
            logger.LogError("Firebase initialization failed with {ExceptionType}.", ex.GetType().Name);
        }
    }

    public bool IsConfigured { get; }

    public async Task<FcmSendResult> SendAsync(string firebaseInstallationId, Guid notificationId, TimeSpan ttl,
        CancellationToken ct)
    {
        if (!IsConfigured) return new(FcmSendOutcome.Configuration, "Configuration", null);
        try
        {
            var message = new Message
            {
                Fid = firebaseInstallationId,
                Notification = new Notification
                {
                    Title = "منصة حلقات القرآن الكريم",
                    Body = "لديك إشعار جديد، افتح التطبيق للاطلاع عليه."
                },
                Data = new Dictionary<string, string>
                {
                    ["notificationId"] = notificationId.ToString(),
                    ["action"] = "open_notification"
                },
                Android = new AndroidConfig
                {
                    TimeToLive = ttl < TimeSpan.Zero ? TimeSpan.Zero : ttl,
                    Notification = new AndroidNotification { Tag = notificationId.ToString() }
                }
            };
            await FirebaseMessaging.DefaultInstance.SendAsync(message, ct);
            return new(FcmSendOutcome.Accepted, null, null);
        }
        catch (FirebaseMessagingException ex)
        {
            return Map(ex);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return new(FcmSendOutcome.Transient, "Unavailable", null);
        }
    }

    private static FcmSendResult Map(FirebaseMessagingException ex)
    {
        var retry = ex.HttpResponse?.Headers.RetryAfter?.Delta;
        return ex.MessagingErrorCode switch
        {
            MessagingErrorCode.Unregistered => new(FcmSendOutcome.Unregistered, "Unregistered", null),
            MessagingErrorCode.InvalidArgument => new(FcmSendOutcome.Permanent, "InvalidArgument", null),
            MessagingErrorCode.SenderIdMismatch => new(FcmSendOutcome.Permanent, "SenderIdMismatch", null),
            MessagingErrorCode.ThirdPartyAuthError => new(FcmSendOutcome.Configuration, "Configuration", retry),
            MessagingErrorCode.QuotaExceeded => new(FcmSendOutcome.Transient, "QuotaExceeded", retry),
            MessagingErrorCode.Unavailable => new(FcmSendOutcome.Transient, "Unavailable", retry),
            MessagingErrorCode.Internal => new(FcmSendOutcome.Transient, "Internal", retry),
            _ => new(FcmSendOutcome.Transient, "Unavailable", retry)
        };
    }
}
