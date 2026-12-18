namespace QuranCircles.Data.Features.Audit;

public enum AuditAction : short
{
    InitialSuperAdminCreated = 1,
    PasswordChanged = 2,
    PasswordReset = 3,
    AccountActivated = 4,
    AccountDeactivated = 5
}
