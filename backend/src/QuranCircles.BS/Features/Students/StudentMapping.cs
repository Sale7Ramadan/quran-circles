using QuranCircles.Data.Features.Students.Models;

namespace QuranCircles.BS.Features.Students;

internal static class StudentMapping
{
    public static StudentDetails Details(StudentEntry entry)
    {
        var a = entry.Account;
        return new(a.Id, a.UserId, a.UserName, a.FullName, a.FatherName, a.MotherName,
            (short)a.Gender, a.BirthYear, a.Country, a.Governorate, a.EducationLevelId,
            a.EducationLevelName,
            a.IsEducationLevelActive, a.PhoneNumber, a.IsActive, a.CreatedAt, a.UpdatedAt, a.Version,
            entry.MembershipId, entry.MosqueId, (short)entry.Status, entry.JoinedAt, entry.EndedAt);
    }
}
