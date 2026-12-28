using QuranCircles.Data.Features.Teachers.Models;

namespace QuranCircles.BS.Features.Teachers;

internal static class TeacherMapping
{
    public static TeacherDetails Details(TeacherEntry entry)
    {
        var a = entry.Account;
        return new(a.Id, a.UserId, a.UserName, a.FullName, (short)a.Gender, a.PhoneNumber,
            a.IsActive, a.CreatedAt, a.UpdatedAt, a.Version, entry.MembershipId, entry.JoinedAt, a.ProfileImagePath != null);
    }

    public static TeacherProfileDetails Profile(TeacherAccount a) =>
        new(a.Id, a.UserId, a.UserName, a.FullName, (short)a.Gender, a.PhoneNumber,
            a.IsActive, a.CreatedAt, a.UpdatedAt, a.Version);
}
