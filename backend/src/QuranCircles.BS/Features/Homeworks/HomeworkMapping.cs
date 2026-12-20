using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Homeworks.Models;

namespace QuranCircles.BS.Features.Homeworks;

internal static class HomeworkMapping
{
    public static HomeworkDetails Details(HomeworkEntry entry)
    {
        var r = entry.Record; var c = entry.Context;
        return new(r.Id, c.StudentId, c.StudentName, c.MosqueId, c.CircleId, c.CircleName,
            r.StudentEnrollmentId, r.CircleTeacherId, c.TeacherId, c.TeacherName,
            r.JuzNumber, r.FromPage, r.ToPage, r.ToPage - r.FromPage + 1, r.Description, r.DueDate,
            r.CreatedAt, r.UpdatedAt, EducationAccess.IsClosed(c), r.Version);
    }

    public static HomeworkListResponse List(HomeworkPage result, int page, int size)
    {
        int pages = (int)Math.Ceiling(result.TotalCount / (double)size);
        return new(result.Items.Select(r => new HomeworkListItem(r.Id, r.StudentId, r.StudentName,
            r.MosqueId, r.CircleId, r.CircleName, r.EnrollmentId, r.AssignmentId, r.TeacherId, r.TeacherName,
            r.CreatedAt, r.DueDate, r.JuzNumber, r.FromPage, r.ToPage, r.ToPage - r.FromPage + 1,
            EducationAccess.IsClosed(r.EnrollmentEndedAt, r.AssignmentEndedAt, r.MembershipEndedAt, r.TeacherMembershipEndedAt), r.Version)).ToArray(),
            page, size, result.TotalCount, pages, page < pages, page > 1);
    }
}
