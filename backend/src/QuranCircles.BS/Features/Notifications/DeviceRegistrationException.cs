namespace QuranCircles.BS.Features.Notifications;

public sealed class DeviceRegistrationException(DeviceRegistrationError error, string? title = null) : Exception
{
    public DeviceRegistrationError Error { get; } = error;
    public string SafeTitle { get; } = title ?? (error == DeviceRegistrationError.Conflict
        ? "تعارض تسجيل الجهاز مع الحالة الحالية."
        : "بيانات تسجيل الجهاز غير صالحة.");
}
