using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Revisions.Models;

namespace QuranCircles.BS.Features.Revisions;

internal static class RevisionMapping
{
    public static RevisionDetails Details(RevisionEntry entry)
    {
        var r = entry.Record; var c = entry.Context;
        return new(r.Id, c.StudentId, c.StudentName, c.MosqueId, c.CircleId, c.CircleName,
            r.StudentEnrollmentId, r.CircleTeacherId, c.TeacherId, c.TeacherName,
            r.RevisionAt, r.JuzNumber, r.FromPage, r.ToPage, r.ToPage - r.FromPage + 1, r.Rating,
            r.RevisionText, r.Notes, r.CreatedAt, r.UpdatedAt, EducationAccess.IsClosed(c), r.Version);
    }

    public static RevisionListResponse List(RevisionPage result, int page, int size)
    {
        int pages = (int)Math.Ceiling(result.TotalCount / (double)size);
        return new(result.Items.Select(r => new RevisionListItem(r.Id, r.StudentId, r.StudentName,
            r.MosqueId, r.CircleId, r.CircleName, r.EnrollmentId, r.AssignmentId, r.TeacherId, r.TeacherName,
            r.RevisionAt, r.JuzNumber, r.FromPage, r.ToPage, r.ToPage - r.FromPage + 1, r.Rating,
            EducationAccess.IsClosed(r.EnrollmentEndedAt, r.AssignmentEndedAt, r.MembershipEndedAt, r.TeacherMembershipEndedAt), r.Version)).ToArray(),
            page, size, result.TotalCount, pages, page < pages, page > 1);
    }
}
