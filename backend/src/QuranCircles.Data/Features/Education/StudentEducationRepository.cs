using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Education;

internal sealed class StudentEducationRepository(QuranCirclesDbContext db, EducationQueries queries) : IStudentEducationRepository
{
    // Kind 1 = recitation, 2 = revision, 3 = homework. These are query labels, not persisted enums.
    private IQueryable<EducationRange> Ranges(EducationReader reader, Guid? mosqueId, Guid studentId, bool includeDeleted)
    {
        var contexts = queries.VisibleContexts(reader).Where(c => c.StudentId == studentId &&
            (!mosqueId.HasValue || c.MosqueId == mosqueId.Value));
        var recitations = from r in db.RecitationRecords.AsNoTracking()
            join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = r.CircleTeacherId }
                equals new { c.EnrollmentId, c.AssignmentId }
            where includeDeleted || r.DeletedAt == null
            select new EducationRange { Kind = 1, EnrollmentId = r.StudentEnrollmentId,
                OccurredAt = r.RecitationAt, FromPage = r.FromPage, ToPage = r.ToPage };
        var revisions = from r in db.RevisionRecords.AsNoTracking()
            join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = r.CircleTeacherId }
                equals new { c.EnrollmentId, c.AssignmentId }
            where includeDeleted || r.DeletedAt == null
            select new EducationRange { Kind = 2, EnrollmentId = r.StudentEnrollmentId,
                OccurredAt = r.RevisionAt, FromPage = r.FromPage, ToPage = r.ToPage };
        var homeworks = from r in db.HomeworkRecords.AsNoTracking()
            join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = r.CircleTeacherId }
                equals new { c.EnrollmentId, c.AssignmentId }
            where includeDeleted || r.DeletedAt == null
            select new EducationRange { Kind = 3, EnrollmentId = r.StudentEnrollmentId,
                OccurredAt = r.CreatedAt, FromPage = r.FromPage, ToPage = r.ToPage };
        return recitations.Concat(revisions).Concat(homeworks);
    }

    public Task<Guid?> OwnStudentIdAsync(Guid userId, CancellationToken ct) =>
        db.Students.Where(s => s.UserId == userId).Select(s => (Guid?)s.Id).SingleOrDefaultAsync(ct);

    public async Task<bool> HasReadContextAsync(EducationReader reader, Guid mosqueId, Guid studentId, CancellationToken ct) =>
        await queries.HasCurrentReadContextAsync(reader, mosqueId, studentId, ct) ||
        (reader.Role == "Teacher" && await Ranges(reader, mosqueId, studentId, true).AnyAsync(ct));

    public async Task<IReadOnlyList<EducationSummaryCounts>> SummaryAsync(EducationReader reader, Guid? mosqueId,
        Guid studentId, EducationFilter filter, CancellationToken ct)
    {
        var rows = Ranges(reader, mosqueId, studentId, false);
        if (filter.EnrollmentId.HasValue) rows = rows.Where(r => r.EnrollmentId == filter.EnrollmentId.Value);
        if (filter.FromDate.HasValue) rows = rows.Where(r => r.OccurredAt >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) rows = rows.Where(r => r.OccurredAt < filter.ToDate.Value);
        var pages = db.Database.SqlQuery<int>($"SELECT generate_series(1, 604) AS \"Value\"");
        return await rows.GroupBy(r => r.Kind).OrderBy(g => g.Key).Select(g => new EducationSummaryCounts(g.Key,
            g.LongCount(), g.Sum(r => (long)r.ToPage - r.FromPage + 1),
            g.Key == 3 ? 0 : pages.Count(p => rows.Any(r => r.Kind == g.Key && r.FromPage <= p && r.ToPage >= p))))
            .ToListAsync(ct);
    }
}
