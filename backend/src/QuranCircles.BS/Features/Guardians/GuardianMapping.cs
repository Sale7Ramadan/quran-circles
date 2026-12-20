using QuranCircles.Data.Features.Guardians.Models;

namespace QuranCircles.BS.Features.Guardians;

internal static class GuardianMapping
{
    public static GuardianDetails Details(GuardianAccount a) =>
        new(a.Id, a.UserId, a.UserName, a.FullName, a.PhoneNumber, a.IsActive, a.CreatedAt, a.UpdatedAt, a.Version);

    public static GuardianChildDetails Child(GuardianChild c) =>
        new(c.Id, c.LinkId, c.LinkedAt, c.FullName, c.Gender, c.BirthYear, c.Country,
            c.EducationLevelName, c.MosqueId, c.MosqueName, c.MembershipId, c.Status,
            c.CircleId, c.CircleName, c.IsCircleActive);

    public static GuardianChildrenResponse Children(GuardianChildPage result, int page, int pageSize)
    {
        int pages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
        return new(result.Items.Select(Child).ToArray(), page, pageSize, result.TotalCount,
            pages, page < pages, page > 1);
    }
}
