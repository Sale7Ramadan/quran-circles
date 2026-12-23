namespace QuranCircles.BS.Features.Notifications;

public sealed class NotificationInboxException(NotificationInboxError error, string? title = null) : Exception
{
    public NotificationInboxError Error { get; } = error;
    public string SafeTitle { get; } = title ?? (error == NotificationInboxError.Missing
        ? "الإشعار غير موجود ضمن النطاق المسموح."
        : "بيانات الإشعارات غير صالحة.");
}
