namespace QuranCircles.BS.Features.Education;

public sealed class EducationException(EducationError error, string? title = null) : Exception
{
    public EducationError Error { get; } = error;
    public string SafeTitle { get; } = title ?? (error switch
    {
        EducationError.Missing => "السجل التعليمي أو الطالب غير موجود ضمن النطاق المسموح.",
        EducationError.Conflict => "تغيرت البيانات أو حالة التسجيل؛ أعد القراءة قبل المحاولة.",
        _ => "البيانات التعليمية غير صالحة."
    });
}
