using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Education;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Recitations.Models;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Recitations;

internal sealed class RecitationRepository(QuranCirclesDbContext db, EducationQueries queries) : IRecitationRepository
{
    private IQueryable<RecitationEntry> Visible(EducationReader reader) =>
        from record in db.RecitationRecords.AsNoTracking()
        join context in queries.VisibleContexts(reader) on new { EnrollmentId = record.StudentEnrollmentId, AssignmentId = record.CircleTeacherId }
            equals new { context.EnrollmentId, context.AssignmentId }
        select new RecitationEntry { Record = record, Context = context };

    public async Task<bool> HasReadContextAsync(EducationReader reader, Guid mosqueId, Guid studentId, CancellationToken ct) =>
        await queries.HasCurrentReadContextAsync(reader, mosqueId, studentId, ct) ||
        (reader.Role == "Teacher" && await Visible(reader).AnyAsync(e =>
            e.Context.MosqueId == mosqueId && e.Context.StudentId == studentId, ct));

    public Task<Guid?> OwnStudentIdAsync(Guid userId, CancellationToken ct) =>
        db.Students.Where(s => s.UserId == userId).Select(s => (Guid?)s.Id).SingleOrDefaultAsync(ct);

    public Task<RecitationEntry?> GetAsync(EducationReader reader, Guid? mosqueId, Guid studentId,
        Guid id, bool includeDeleted, CancellationToken ct) =>
        Visible(reader).SingleOrDefaultAsync(e => e.Record.Id == id && e.Context.StudentId == studentId &&
            (!mosqueId.HasValue || e.Context.MosqueId == mosqueId.Value) &&
            (includeDeleted || e.Record.DeletedAt == null), ct);

    public async Task<RecitationPage> ListAsync(EducationReader reader, Guid? mosqueId, Guid studentId,
        EducationFilter filter, CancellationToken ct)
    {
        var query = Visible(reader).Where(e => e.Context.StudentId == studentId && e.Record.DeletedAt == null);
        if (mosqueId.HasValue) query = query.Where(e => e.Context.MosqueId == mosqueId.Value);
        if (filter.EnrollmentId.HasValue) query = query.Where(e => e.Record.StudentEnrollmentId == filter.EnrollmentId);
        if (filter.FromDate.HasValue) query = query.Where(e => e.Record.RecitationAt >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(e => e.Record.RecitationAt < filter.ToDate.Value);
        int count = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(e => e.Record.RecitationAt)
            .ThenByDescending(e => e.Record.CreatedAt).ThenBy(e => e.Record.Id)
            .Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize)
            .Select(e => new RecitationSummary
            {
                Id = e.Record.Id, StudentId = e.Context.StudentId, StudentName = e.Context.StudentName,
                MosqueId = e.Context.MosqueId, CircleId = e.Context.CircleId, CircleName = e.Context.CircleName,
                EnrollmentId = e.Record.StudentEnrollmentId, AssignmentId = e.Record.CircleTeacherId,
                TeacherId = e.Context.TeacherId, TeacherName = e.Context.TeacherName,
                RecitationAt = e.Record.RecitationAt, JuzNumber = e.Record.JuzNumber,
                FromPage = e.Record.FromPage, ToPage = e.Record.ToPage, Rating = e.Record.Rating, Version = e.Record.Version,
                EnrollmentEndedAt = e.Context.EnrollmentEndedAt, AssignmentEndedAt = e.Context.AssignmentEndedAt,
                MembershipEndedAt = e.Context.MembershipEndedAt, TeacherMembershipEndedAt = e.Context.TeacherMembershipEndedAt
            }).ToListAsync(ct);
        return new(rows, count);
    }

    public async Task<RecitationRecord?> LockAsync(Guid id, CancellationToken ct) =>
        (await db.RecitationRecords.FromSql($"""
            SELECT r.*, r.xmin FROM "RecitationRecords" r WHERE r."Id" = {id} FOR UPDATE OF r
            """).ToListAsync(ct)).SingleOrDefault();

    public void Add(RecitationRecord record) => db.RecitationRecords.Add(record);
}
