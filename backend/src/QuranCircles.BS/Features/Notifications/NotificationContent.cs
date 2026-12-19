using QuranCircles.Data.Features.Notifications;

namespace QuranCircles.BS.Features.Notifications;

internal static class NotificationContent
{
    public static (string Title, string Body) Create(NotificationType type, string studentName) => type switch
    {
        NotificationType.RecitationCreated => ("تسميع جديد", $"تم تسجيل تسميع للطالب {studentName}."),
        NotificationType.RecitationUpdated => ("تعديل تسميع", $"تم تعديل سجل تسميع للطالب {studentName}."),
        NotificationType.RecitationDeleted => ("حذف تسميع", $"تم حذف سجل تسميع للطالب {studentName}."),
        NotificationType.RevisionCreated => ("مراجعة جديدة", $"تم تسجيل مراجعة للطالب {studentName}."),
        NotificationType.RevisionUpdated => ("تعديل مراجعة", $"تم تعديل سجل مراجعة للطالب {studentName}."),
        NotificationType.RevisionDeleted => ("حذف مراجعة", $"تم حذف سجل مراجعة للطالب {studentName}."),
        NotificationType.HomeworkCreated => ("واجب جديد", $"تم تسجيل واجب للطالب {studentName}."),
        NotificationType.HomeworkUpdated => ("تعديل واجب", $"تم تعديل واجب للطالب {studentName}."),
        NotificationType.HomeworkDeleted => ("حذف واجب", $"تم حذف واجب للطالب {studentName}."),
        NotificationType.ExaminationCreated => ("اختبار جديد", $"تم تسجيل اختبار للطالب {studentName}."),
        NotificationType.ExaminationUpdated => ("تعديل اختبار", $"تم تعديل اختبار للطالب {studentName}."),
        NotificationType.ExaminationDeleted => ("حذف اختبار", $"تم حذف اختبار للطالب {studentName}."),
        NotificationType.AbsenceRecorded => ("تسجيل غياب", $"تم تسجيل غياب للطالب {studentName}."),
        NotificationType.AttendanceCorrected => ("تصحيح حضور", $"تم تصحيح سجل حضور للطالب {studentName}."),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
