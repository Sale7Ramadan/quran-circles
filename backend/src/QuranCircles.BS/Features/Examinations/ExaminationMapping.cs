using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Examinations;
using QuranCircles.Data.Features.Examinations.Models;

namespace QuranCircles.BS.Features.Examinations;

internal static class ExaminationMapping
{
    public static ExaminationDetails Details(ExaminationEntry entry)
    {
        var r = entry.Record; var c = entry.Context;
        return new(r.Id, c.StudentId, c.StudentName, c.MosqueId, c.CircleId, c.CircleName,
            r.StudentEnrollmentId, r.CircleTeacherId, c.TeacherId, c.TeacherName,
            r.Title, r.ExaminationAt, (short)r.Result, r.Notes, Percentage(entry.Questions),
            entry.Questions.Select(q => new ExaminationQuestionDetails(q.Id, q.QuestionNumber, q.QuestionText,
                q.MaxScore, q.ObtainedScore, q.Notes)).ToArray(),
            r.CreatedAt, r.UpdatedAt, EducationAccess.IsClosed(c), r.Version);
    }

    public static ExaminationListResponse List(ExaminationPage result, int page, int size)
    {
        int pages = (int)Math.Ceiling(result.TotalCount / (double)size);
        return new(result.Items.Select(r => new ExaminationListItem(r.Id, r.StudentId, r.StudentName,
            r.MosqueId, r.CircleId, r.CircleName, r.EnrollmentId, r.AssignmentId, r.TeacherId, r.TeacherName,
            r.Title, r.ExaminationAt, (short)r.Result, r.QuestionCount, Percentage(r.ObtainedTotal, r.MaxTotal),
            EducationAccess.IsClosed(r.EnrollmentEndedAt, r.AssignmentEndedAt, r.MembershipEndedAt, r.TeacherMembershipEndedAt),
            r.Version)).ToArray(),
            page, size, result.TotalCount, pages, page < pages, page > 1);
    }

    public static decimal? Percentage(IReadOnlyList<ExaminationQuestion> questions)
    {
        decimal obtained = 0, max = 0; var scored = false;
        foreach (var question in questions)
        {
            if (question.MaxScore is not decimal value) continue;
            scored = true; max += value; obtained += question.ObtainedScore ?? 0;
        }
        return scored && max > 0 ? decimal.Round(obtained / max * 100, 2, MidpointRounding.AwayFromZero) : null;
    }

    public static decimal? Percentage(decimal? obtained, decimal? max) =>
        obtained.HasValue && max is > 0 ? decimal.Round(obtained.Value / max.Value * 100, 2, MidpointRounding.AwayFromZero) : null;
}
