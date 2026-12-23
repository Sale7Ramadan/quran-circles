using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Education;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Examinations.Models;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Examinations;

internal sealed class ExaminationRepository(QuranCirclesDbContext db, EducationQueries queries) : IExaminationRepository
{
    private IQueryable<Examination> VisibleRecords(EducationReader reader) =>
        from record in db.Examinations.AsNoTracking()
        join context in queries.VisibleContexts(reader) on new { EnrollmentId = record.StudentEnrollmentId, AssignmentId = record.CircleTeacherId }
            equals new { context.EnrollmentId, context.AssignmentId }
        select record;

    public async Task<bool> HasReadContextAsync(EducationReader reader, Guid mosqueId, Guid studentId, CancellationToken ct) =>
        await queries.HasCurrentReadContextAsync(reader, mosqueId, studentId, ct) ||
        (reader.Role == "Teacher" && await (
            from record in VisibleRecords(reader)
            join context in queries.VisibleContexts(reader) on new { EnrollmentId = record.StudentEnrollmentId, AssignmentId = record.CircleTeacherId }
                equals new { context.EnrollmentId, context.AssignmentId }
            where context.MosqueId == mosqueId && context.StudentId == studentId
            select record.Id).AnyAsync(ct));

    public Task<Guid?> OwnStudentIdAsync(Guid userId, CancellationToken ct) =>
        db.Students.Where(s => s.UserId == userId).Select(s => (Guid?)s.Id).SingleOrDefaultAsync(ct);

    public async Task<ExaminationEntry?> GetAsync(EducationReader reader, Guid? mosqueId, Guid studentId,
        Guid id, bool includeDeleted, CancellationToken ct)
    {
        var match = await (
            from record in db.Examinations.AsNoTracking()
            join context in queries.VisibleContexts(reader) on new { EnrollmentId = record.StudentEnrollmentId, AssignmentId = record.CircleTeacherId }
                equals new { context.EnrollmentId, context.AssignmentId }
            where record.Id == id && context.StudentId == studentId &&
                (!mosqueId.HasValue || context.MosqueId == mosqueId.Value) &&
                (includeDeleted || record.DeletedAt == null)
            select new { record, context }).SingleOrDefaultAsync(ct);
        if (match == null) return null;
        var questions = await db.ExaminationQuestions.AsNoTracking()
            .Where(q => q.ExaminationId == id).OrderBy(q => q.QuestionNumber).ThenBy(q => q.Id).ToListAsync(ct);
        return new() { Record = match.record, Context = match.context, Questions = questions };
    }

    public async Task<ExaminationPage> ListAsync(EducationReader reader, Guid? mosqueId, Guid studentId,
        ExaminationFilter filter, CancellationToken ct)
    {
        var query =
            from record in db.Examinations.AsNoTracking()
            join context in queries.VisibleContexts(reader) on new { EnrollmentId = record.StudentEnrollmentId, AssignmentId = record.CircleTeacherId }
                equals new { context.EnrollmentId, context.AssignmentId }
            where context.StudentId == studentId && record.DeletedAt == null
            select new { record, context };
        if (mosqueId.HasValue) query = query.Where(e => e.context.MosqueId == mosqueId.Value);
        if (filter.EnrollmentId.HasValue) query = query.Where(e => e.record.StudentEnrollmentId == filter.EnrollmentId);
        if (filter.FromDate.HasValue) query = query.Where(e => e.record.ExaminationAt >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(e => e.record.ExaminationAt < filter.ToDate.Value);
        if (filter.Result.HasValue) query = query.Where(e => e.record.Result == filter.Result.Value);
        int count = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(e => e.record.ExaminationAt).ThenBy(e => e.record.Id)
            .Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize)
            .Select(e => new ExaminationSummary
            {
                Id = e.record.Id, StudentId = e.context.StudentId, StudentName = e.context.StudentName,
                MosqueId = e.context.MosqueId, CircleId = e.context.CircleId, CircleName = e.context.CircleName,
                EnrollmentId = e.record.StudentEnrollmentId, AssignmentId = e.record.CircleTeacherId,
                TeacherId = e.context.TeacherId, TeacherName = e.context.TeacherName,
                Title = e.record.Title, ExaminationAt = e.record.ExaminationAt, Result = e.record.Result,
                QuestionCount = db.ExaminationQuestions.Count(q => q.ExaminationId == e.record.Id),
                ObtainedTotal = db.ExaminationQuestions.Where(q => q.ExaminationId == e.record.Id && q.MaxScore != null)
                    .Sum(q => q.ObtainedScore),
                MaxTotal = db.ExaminationQuestions.Where(q => q.ExaminationId == e.record.Id && q.MaxScore != null)
                    .Sum(q => q.MaxScore),
                EnrollmentEndedAt = e.context.EnrollmentEndedAt, AssignmentEndedAt = e.context.AssignmentEndedAt,
                MembershipEndedAt = e.context.MembershipEndedAt, TeacherMembershipEndedAt = e.context.TeacherMembershipEndedAt,
                Version = e.record.Version
            }).ToListAsync(ct);
        return new(rows, count);
    }

    public async Task<Examination?> LockAsync(Guid id, CancellationToken ct) =>
        (await db.Examinations.FromSql($"""
            SELECT e.*, e.xmin FROM "Examinations" e WHERE e."Id" = {id} FOR UPDATE OF e
            """).ToListAsync(ct)).SingleOrDefault();

    public async Task<IReadOnlyList<ExaminationQuestion>> QuestionsAsync(Guid examinationId, CancellationToken ct) =>
        await db.ExaminationQuestions.Where(q => q.ExaminationId == examinationId)
            .OrderBy(q => q.QuestionNumber).ThenBy(q => q.Id).ToListAsync(ct);

    public void Add(Examination record) => db.Examinations.Add(record);
    public void Add(ExaminationQuestion question) => db.ExaminationQuestions.Add(question);
    public void Remove(IReadOnlyList<ExaminationQuestion> questions) => db.ExaminationQuestions.RemoveRange(questions);
}
