namespace QuranCircles.BS.Features.Accounts;

public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public static bool IsKnown(string? role) =>
        role is SuperAdmin or "MosqueAdmin" or "Teacher" or "Guardian" or "Student";
}
