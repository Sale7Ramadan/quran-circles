namespace QuranCircles.Data.Features.Audit;

public enum AuditAction : short
{
    InitialSuperAdminCreated = 1,
    PasswordChanged = 2,
    PasswordReset = 3,
    AccountActivated = 4,
    AccountDeactivated = 5,
    MosqueCreated = 6,
    MosqueUpdated = 7,
    MosqueActivated = 8,
    MosqueDeactivated = 9,
    MosqueAdminCreated = 10,
    MosqueAdminUpdated = 11,
    MosqueAdminAssigned = 12,
    MosqueAdminAssignmentEnded = 13,
    EducationLevelCreated = 14,
    EducationLevelUpdated = 15,
    EducationLevelActivated = 16,
    EducationLevelDeactivated = 17,
    EducationLevelDeleted = 18,
    TeacherCreated = 19,
    TeacherUpdated = 20,
    TeacherLinked = 21,
    TeacherMembershipEnded = 22,
    PhoneNumberChanged = 23,
    StudentCreated = 24,
    StudentUpdated = 25,
    StudentMembershipEnded = 26,
    StudentRejoined = 27
}
