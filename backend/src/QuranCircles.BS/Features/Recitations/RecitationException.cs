namespace QuranCircles.BS.Features.Recitations;

public sealed class RecitationException(RecitationError error, string? title = null) : Exception
{
    public RecitationError Error { get; } = error;
    public string SafeTitle { get; } = title ?? (error switch
    {
        RecitationError.Missing => "سجل التسميع أو الطالب غير موجود ضمن النطاق المسموح.",
        RecitationError.Conflict => "تغيرت البيانات أو حالة التسجيل؛ أعد القراءة قبل المحاولة.",
        _ => "بيانات التسميع غير صالحة."
    });
}
