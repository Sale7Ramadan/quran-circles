using System.Text.Json;
using System.Text.Json.Serialization;
using QuranCircles.BS.Features.Audit.Models;
using QuranCircles.Data.Features.Audit;

namespace QuranCircles.BS.Features.Audit;

internal static class AuditContract
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.Strict
    };

    private static readonly JsonSerializerOptions PatchJson = new(Json)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    // Existing partial updates supply just the changed fields. Preserve explicit nulls.
    internal static T? Changes<T>(Dictionary<string, object?>? changes) where T : AuditValues
    {
        if (changes == null) return null;
        var safe = changes.Where(p => p.Key is not ("phoneNumber" or "fatherName" or "motherName"))
            .ToDictionary(p => p.Key, p => p.Value);
        if (safe.Count == 0) return null;
        var value = JsonSerializer.SerializeToElement(safe, Json).Deserialize<T>(PatchJson)!;
        value.ChangedFields = safe.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return value;
    }

    internal static string? Write(AuditAction action, AuditValues? value)
    {
        if (value == null) return null;
        if (value.GetType() != Contract(action)) throw new InvalidOperationException("Invalid audit payload.");
        return Project(value, value.ChangedFields).GetRawText();
    }

    // Rebuild even legacy JSON through a closed contract. Unknown fields (also in children)
    // never reach the API. No fallback to raw JSON for an unknown action or invalid shape.
    internal static JsonElement? Read(AuditAction action, string? json)
    {
        if (json == null || Contract(action) is not { } type) return null;
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            var value = (AuditValues)root.Deserialize(type, Json)!;
            return Project(value, root.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.OrdinalIgnoreCase));
        }
        catch (JsonException) { return null; }
    }

    private static JsonElement Project(AuditValues value, HashSet<string>? fields)
    {
        var source = JsonSerializer.SerializeToElement(value, value.GetType(), Json);
        return JsonSerializer.SerializeToElement(source.EnumerateObject()
            .Where(p => fields?.Contains(p.Name) ?? p.Value.ValueKind != JsonValueKind.Null)
            .ToDictionary(p => p.Name, p => p.Value));
    }

    private static Type? Contract(AuditAction action) => action switch
    {
        AuditAction.InitialSuperAdminCreated => typeof(BootstrapAudit),
        AuditAction.AccountActivated or AuditAction.AccountDeactivated => typeof(AccountStateAudit),
        AuditAction.MosqueCreated or AuditAction.MosqueUpdated or
            AuditAction.MosqueActivated or AuditAction.MosqueDeactivated => typeof(MosqueAudit),
        AuditAction.MosqueAdminCreated or AuditAction.MosqueAdminUpdated => typeof(AdministratorAudit),
        AuditAction.MosqueAdminAssigned or AuditAction.MosqueAdminAssignmentEnded => typeof(AdminAssignmentAudit),
        AuditAction.EducationLevelCreated or AuditAction.EducationLevelUpdated or
            AuditAction.EducationLevelActivated or AuditAction.EducationLevelDeactivated or
            AuditAction.EducationLevelDeleted or AuditAction.CircleLevelCreated or
            AuditAction.CircleLevelUpdated or AuditAction.CircleLevelActivated or
            AuditAction.CircleLevelDeactivated or AuditAction.CircleLevelDeleted => typeof(LevelAudit),
        AuditAction.TeacherCreated or AuditAction.TeacherUpdated => typeof(TeacherAudit),
        AuditAction.TeacherLinked or AuditAction.TeacherMembershipEnded => typeof(TeacherMembershipAudit),
        AuditAction.StudentCreated or AuditAction.StudentUpdated => typeof(StudentAudit),
        AuditAction.StudentMembershipEnded or AuditAction.StudentRejoined => typeof(StudentMembershipAudit),
        AuditAction.GuardianCreated or AuditAction.GuardianUpdated => typeof(GuardianAudit),
        AuditAction.GuardianLinked or AuditAction.GuardianLinkEnded => typeof(GuardianLinkAudit),
        AuditAction.CircleCreated or AuditAction.CircleUpdated or
            AuditAction.CircleActivated or AuditAction.CircleDeactivated or
            AuditAction.CircleDeleted or AuditAction.CircleSchedulesChanged => typeof(CircleAudit),
        AuditAction.CircleTeacherAssigned or AuditAction.CircleTeacherAssignmentEnded => typeof(AssignmentAudit),
        AuditAction.StudentEnrolled or AuditAction.StudentEnrollmentEnded or
            AuditAction.StudentTransferred => typeof(EnrollmentAudit),
        AuditAction.RecitationCreated or AuditAction.RecitationUpdated => typeof(RecitationAudit),
        AuditAction.RevisionCreated or AuditAction.RevisionUpdated => typeof(RevisionAudit),
        AuditAction.HomeworkCreated or AuditAction.HomeworkUpdated => typeof(HomeworkAudit),
        AuditAction.RecitationDeleted or AuditAction.RevisionDeleted or
            AuditAction.HomeworkDeleted or AuditAction.ExaminationDeleted => typeof(DeletionAudit),
        AuditAction.CircleSessionCreated => typeof(SessionAudit),
        AuditAction.TeacherCheckInRecorded => typeof(SessionAudit),
        AuditAction.AttendanceCreated or AuditAction.AttendanceUpdated or
            AuditAction.AttendanceDeleted => typeof(AttendanceAudit),
        AuditAction.ExaminationCreated or AuditAction.ExaminationUpdated => typeof(ExamAudit),
        AuditAction.LibraryCategoryCreated or AuditAction.LibraryCategoryUpdated or
            AuditAction.LibraryCategoryDeleted => typeof(CategoryAudit),
        AuditAction.LibraryContentCreated or AuditAction.LibraryContentUpdated or
            AuditAction.LibraryContentDeleted or AuditAction.LibraryContentPublished or
            AuditAction.LibraryContentUnpublished => typeof(ContentAudit),
        AuditAction.LibrarySectionCreated or AuditAction.LibrarySectionUpdated or
            AuditAction.LibrarySectionDeleted => typeof(SectionAudit),
        AuditAction.LibrarySectionsReordered => typeof(SectionsAudit),
        AuditAction.LibraryCategoryImageChanged or AuditAction.LibraryCoverChanged => typeof(ImageAudit),
        AuditAction.LibraryAttachmentCreated or AuditAction.LibraryAttachmentDeleted => typeof(AttachmentAudit),
        AuditAction.LibraryAttachmentsReordered => typeof(AttachmentsAudit),
        // Password and phone changes have metadata only.
        _ => null
    };
}
