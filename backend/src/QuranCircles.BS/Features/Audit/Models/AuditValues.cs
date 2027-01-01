namespace QuranCircles.BS.Features.Audit.Models;

// Only explicit scalar fields and closed child DTOs may enter an audit snapshot.
internal abstract record AuditValues
{
    internal HashSet<string>? ChangedFields { get; set; }
}

internal sealed record AuditSchedule(short DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, bool? IsActive = null);
internal sealed record AuditQuestion(short QuestionNumber, string? QuestionText, decimal? MaxScore,
    decimal? ObtainedScore, string? Notes);

internal sealed record BootstrapAudit(string? Role = null, bool? IsActive = null, string? Source = null) : AuditValues;

internal sealed record AccountStateAudit(bool? IsActive = null) : AuditValues;

internal sealed record MosqueAudit(string? Name = null, string? Description = null, string? Address = null,
    bool? IsActive = null, bool? HasLogo = null, string? LogoAction = null) : AuditValues;

internal sealed record AdministratorAudit(string? UserName = null, bool? IsActive = null, string? Role = null) : AuditValues;

internal sealed record AdminAssignmentAudit(Guid? UserId = null, DateTime? AssignedAt = null,
    DateTime? EndedAt = null) : AuditValues;

internal sealed record LevelAudit(string? Name = null, string? Description = null, int? DisplayOrder = null,
    bool? IsActive = null) : AuditValues;

internal sealed record TeacherAudit(Guid? UserId = null, string? UserName = null, string? FullName = null,
    int? Gender = null, Guid? MembershipId = null, DateTime? JoinedAt = null, bool? HasPhoto = null,
    string? PhotoAction = null) : AuditValues;

internal sealed record TeacherMembershipAudit(Guid? TeacherId = null, DateTime? JoinedAt = null,
    DateTime? EndedAt = null, Guid? EndedByUserId = null) : AuditValues;

internal sealed record StudentAudit(Guid? UserId = null, string? UserName = null, string? FullName = null,
    int? Gender = null, int? BirthYear = null, string? Country = null,
    string? Governorate = null, int? EducationLevelId = null,
    Guid? MembershipId = null, DateTime? JoinedAt = null, int? Status = null) : AuditValues;

internal sealed record StudentMembershipAudit(int? Status = null, DateTime? EndedAt = null,
    Guid? PreviousMembershipId = null, DateTime? JoinedAt = null) : AuditValues;

internal sealed record GuardianAudit(Guid? UserId = null, string? UserName = null, string? FullName = null,
    Guid? StudentId = null, Guid? LinkId = null, DateTime? LinkedAt = null) : AuditValues;

internal sealed record GuardianLinkAudit(Guid? GuardianId = null, DateTime? LinkedAt = null,
    DateTime? EndedAt = null) : AuditValues;

internal sealed record CircleAudit(string? Name = null, string? Description = null, int? Gender = null,
    Guid? LevelId = null, bool? IsActive = null, Guid? TeacherId = null,
    IReadOnlyList<AuditSchedule>? Schedules = null, string? Reason = null) : AuditValues;

internal sealed record AssignmentAudit(Guid? CircleId = null, Guid? TeacherId = null,
    Guid? TeacherMosqueId = null, DateTime? AssignedAt = null, DateTime? EndedAt = null, string? Reason = null) : AuditValues;

internal sealed record EnrollmentAudit(Guid? StudentId = null, Guid? MembershipId = null, Guid? CircleId = null,
    DateTime? EnrolledAt = null, DateTime? EndedAt = null, Guid? EnrollmentId = null,
    Guid? PreviousEnrollmentId = null, DateTime? SourceEndedAt = null, string? Reason = null) : AuditValues;

internal sealed record RecitationAudit(Guid? StudentId = null, Guid? EnrollmentId = null,
    Guid? AssignmentId = null, Guid? CircleId = null, DateTime? RecitationAt = null, int? JuzNumber = null,
    int? FromPage = null, int? ToPage = null, short? Rating = null, string? MemorizationText = null, string? RecitationText = null,
    string? Notes = null) : AuditValues;

internal sealed record RevisionAudit(Guid? StudentId = null, Guid? EnrollmentId = null, Guid? AssignmentId = null,
    Guid? CircleId = null, DateTime? RevisionAt = null, int? JuzNumber = null, int? FromPage = null,
    int? ToPage = null, string? RevisionText = null, string? Notes = null, int? Rating = null) : AuditValues;

internal sealed record HomeworkAudit(Guid? StudentId = null, Guid? EnrollmentId = null, Guid? AssignmentId = null,
    Guid? CircleId = null, DateTime? CreatedAt = null, int? JuzNumber = null, int? FromPage = null,
    int? ToPage = null, string? Description = null, DateOnly? DueDate = null) : AuditValues;

internal sealed record DeletionAudit(DateTime? DeletedAt = null) : AuditValues;

internal sealed record SessionAudit(Guid? CircleId = null, Guid? CircleTeacherId = null,
    DateOnly? SessionDate = null, TimeOnly? StartTime = null, TimeOnly? EndTime = null) : AuditValues;

internal sealed record AttendanceAudit(Guid? StudentId = null, Guid? StudentEnrollmentId = null,
    Guid? CircleSessionId = null, int? Status = null, string? Notes = null, DateTime? DeletedAt = null) : AuditValues;

internal sealed record ExamAudit(Guid? StudentId = null, Guid? EnrollmentId = null, Guid? AssignmentId = null,
    Guid? CircleId = null, string? Title = null, DateTime? ExaminationAt = null, int? Result = null,
    string? Notes = null, IReadOnlyList<AuditQuestion>? Questions = null) : AuditValues;

internal sealed record CategoryAudit(string? Name = null, string? Description = null, int? DisplayOrder = null,
    bool? IsActive = null) : AuditValues;

internal sealed record ContentAudit(Guid? CategoryId = null, string? Title = null, string? Description = null,
    int? DisplayOrder = null, bool? IsPublished = null) : AuditValues;

internal sealed record SectionAudit(Guid? ContentId = null, string? Title = null, string? Body = null,
    int? DisplayOrder = null) : AuditValues;

internal sealed record SectionsAudit(IReadOnlyList<Guid>? SectionIds = null) : AuditValues;

internal sealed record ImageAudit(bool? HasImage = null) : AuditValues;

internal sealed record AttachmentAudit(Guid? Id = null, Guid? SectionId = null, string? FileType = null,
    long? FileSizeBytes = null, int? DisplayOrder = null) : AuditValues;

internal sealed record AttachmentsAudit(IReadOnlyList<Guid>? AttachmentIds = null) : AuditValues;
