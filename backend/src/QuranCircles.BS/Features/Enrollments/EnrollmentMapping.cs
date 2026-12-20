using QuranCircles.Data.Features.Enrollments.Models;

namespace QuranCircles.BS.Features.Enrollments;

internal static class EnrollmentMapping
{
    public static EnrollmentDetails Details(EnrollmentEntry entry)
    {
        var e = entry.Enrollment;
        return new(e.Id, entry.StudentId, e.StudentMosqueId, e.MosqueId, entry.MosqueName,
            e.CircleId, entry.CircleName, entry.IsCircleActive, entry.IsMosqueActive, e.EnrolledAt, e.EndedAt);
    }

    public static EnrollmentListResponse List(EnrollmentPage page, int number, int size)
    {
        int pages = (int)Math.Ceiling(page.TotalCount / (double)size);
        return new(page.Items.Select(Details).ToArray(), number, size, page.TotalCount,
            pages, number < pages, number > 1);
    }

    public static EnrollmentRosterResponse Roster(EnrollmentRosterPage page, int number, int size)
    {
        int pages = (int)Math.Ceiling(page.TotalCount / (double)size);
        return new(page.Items.Select(s => new EnrollmentRosterDetails(s.StudentId, s.MembershipId,
            s.EnrollmentId, s.FullName, s.Gender, s.BirthYear, s.EducationLevelName,
            s.IsAccountActive, s.EnrolledAt)).ToArray(), number, size, page.TotalCount,
            pages, number < pages, number > 1);
    }

    public static TeacherCircleListResponse TeacherCircles(TeacherCirclePage page, int number, int size)
    {
        int pages = (int)Math.Ceiling(page.TotalCount / (double)size);
        return new(page.Items.Select(e => new TeacherCircleDetails(e.AssignmentId, e.MembershipId,
            e.CircleId, e.CircleName, e.Gender, e.LevelId, e.IsCircleActive, e.MosqueId, e.MosqueName,
            e.IsMosqueActive, e.AssignedAt, e.EndedAt)).ToArray(), number, size, page.TotalCount,
            pages, number < pages, number > 1);
    }
}
