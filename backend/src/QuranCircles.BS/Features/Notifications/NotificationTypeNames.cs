using QuranCircles.Data.Features.Notifications;

namespace QuranCircles.BS.Features.Notifications;

internal static class NotificationTypeNames
{
    public static string Format(NotificationType type) => type switch
    {
        NotificationType.RecitationCreated => "recitation_created",
        NotificationType.RecitationUpdated => "recitation_updated",
        NotificationType.RecitationDeleted => "recitation_deleted",
        NotificationType.RevisionCreated => "revision_created",
        NotificationType.RevisionUpdated => "revision_updated",
        NotificationType.RevisionDeleted => "revision_deleted",
        NotificationType.HomeworkCreated => "homework_created",
        NotificationType.HomeworkUpdated => "homework_updated",
        NotificationType.HomeworkDeleted => "homework_deleted",
        NotificationType.ExaminationCreated => "examination_created",
        NotificationType.ExaminationUpdated => "examination_updated",
        NotificationType.ExaminationDeleted => "examination_deleted",
        NotificationType.AbsenceRecorded => "absence_recorded",
        NotificationType.AttendanceCorrected => "attendance_corrected",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    public static bool TryParse(string? value, out NotificationType type)
    {
        type = value switch
        {
            "recitation_created" => NotificationType.RecitationCreated,
            "recitation_updated" => NotificationType.RecitationUpdated,
            "recitation_deleted" => NotificationType.RecitationDeleted,
            "revision_created" => NotificationType.RevisionCreated,
            "revision_updated" => NotificationType.RevisionUpdated,
            "revision_deleted" => NotificationType.RevisionDeleted,
            "homework_created" => NotificationType.HomeworkCreated,
            "homework_updated" => NotificationType.HomeworkUpdated,
            "homework_deleted" => NotificationType.HomeworkDeleted,
            "examination_created" => NotificationType.ExaminationCreated,
            "examination_updated" => NotificationType.ExaminationUpdated,
            "examination_deleted" => NotificationType.ExaminationDeleted,
            "absence_recorded" => NotificationType.AbsenceRecorded,
            "attendance_corrected" => NotificationType.AttendanceCorrected,
            _ => 0
        };
        return type != 0;
    }
}
