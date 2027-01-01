using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Recitations.Models;

namespace QuranCircles.BS.Features.Recitations;

internal static class RecitationMapping
{
    public static RecitationDetails Details(RecitationEntry entry)
    {
        var r = entry.Record; var c = entry.Context;
        return new(r.Id, c.StudentId, c.StudentName, c.MosqueId, c.CircleId, c.CircleName,
            r.StudentEnrollmentId, r.CircleTeacherId, c.TeacherId, c.TeacherName,
            r.RecitationAt, r.JuzNumber, r.FromPage, r.ToPage, r.ToPage - r.FromPage + 1, r.Rating,
            r.MemorizationText, r.RecitationText, r.Notes, r.CreatedAt, r.UpdatedAt, EducationAccess.IsClosed(c), r.Version);
    }

    public static RecitationListResponse List(RecitationPage result, int page, int size)
    {
        int pages = (int)Math.Ceiling(result.TotalCount / (double)size);
        return new(result.Items.Select(r => new RecitationListItem(r.Id, r.StudentId, r.StudentName,
            r.MosqueId, r.CircleId, r.CircleName, r.EnrollmentId, r.AssignmentId, r.TeacherId, r.TeacherName,
            r.RecitationAt, r.JuzNumber, r.FromPage, r.ToPage, r.ToPage - r.FromPage + 1, r.Rating,
            EducationAccess.IsClosed(r.EnrollmentEndedAt, r.AssignmentEndedAt, r.MembershipEndedAt, r.TeacherMembershipEndedAt), r.Version)).ToArray(),
            page, size, result.TotalCount, pages, page < pages, page > 1);
    }
}
