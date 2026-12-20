using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Recitations.Models;

namespace QuranCircles.Data.Features.Recitations;

internal sealed class RecitationRepository(QuranCirclesDbContext db) : IRecitationRepository
{
    private IQueryable<RecitationContextData> Contexts =>
        from enrollment in db.StudentEnrollments.AsNoTracking()
        join membership in db.StudentMosques on enrollment.StudentMosqueId equals membership.Id
        join student in db.Students on membership.StudentId equals student.Id
        join studentUser in db.Users on student.UserId equals studentUser.Id
        join circle in db.Circles on enrollment.CircleId equals circle.Id
        join mosque in db.Mosques on enrollment.MosqueId equals mosque.Id
        join assignment in db.CircleTeachers on circle.Id equals assignment.CircleId
        join teacherMembership in db.TeacherMosques on assignment.TeacherMosqueId equals teacherMembership.Id
        join teacher in db.Teachers on teacherMembership.TeacherId equals teacher.Id
        join teacherUser in db.Users on teacher.UserId equals teacherUser.Id
        select new RecitationContextData
        {
            StudentId = student.Id, StudentUserId = student.UserId, StudentName = student.FullName,
            IsStudentActive = studentUser.IsActive,
            IsStudentRole = db.UserRoles.Any(l => l.UserId == student.UserId && db.Roles.Any(r => r.Id == l.RoleId && r.Name == "Student")),
            MembershipId = membership.Id, MembershipStatus = (short)membership.Status,
            StudentJoinedAt = membership.JoinedAt, MembershipEndedAt = membership.EndedAt,
            EnrollmentId = enrollment.Id, EnrolledAt = enrollment.EnrolledAt, EnrollmentEndedAt = enrollment.EndedAt,
            MosqueId = mosque.Id, IsMosqueActive = mosque.IsActive, CircleId = circle.Id,
            CircleName = circle.Name, IsCircleActive = circle.IsActive,
            AssignmentId = assignment.Id, AssignedAt = assignment.AssignedAt, AssignmentEndedAt = assignment.EndedAt,
            TeacherJoinedAt = teacherMembership.JoinedAt, TeacherMembershipEndedAt = teacherMembership.EndedAt,
            TeacherId = teacher.Id, TeacherUserId = teacher.UserId, TeacherName = teacher.FullName,
            IsTeacherActive = teacherUser.IsActive,
            IsTeacherRole = db.UserRoles.Any(l => l.UserId == teacher.UserId && db.Roles.Any(r => r.Id == l.RoleId && r.Name == "Teacher"))
        };

    private IQueryable<RecitationEntry> Entries =>
        from record in db.RecitationRecords.AsNoTracking()
        join context in Contexts on new { EnrollmentId = record.StudentEnrollmentId, AssignmentId = record.CircleTeacherId }
            equals new { context.EnrollmentId, context.AssignmentId }
        select new RecitationEntry { Record = record, Context = context };

    private IQueryable<Guid> OwnCircles(Guid userId) =>
        from assignment in db.CircleTeachers
        join membership in db.TeacherMosques on assignment.TeacherMosqueId equals membership.Id
        join teacher in db.Teachers on membership.TeacherId equals teacher.Id
        where teacher.UserId == userId && assignment.EndedAt == null && membership.EndedAt == null
        select assignment.CircleId;

    private IQueryable<StudentMosqueMembership> CurrentStudents(Guid userId) =>
        from enrollment in db.StudentEnrollments
        join membership in db.StudentMosques on enrollment.StudentMosqueId equals membership.Id
        where membership.EndedAt == null &&
            membership.Status == StudentMembershipStatus.Active && enrollment.EndedAt == null &&
            OwnCircles(userId).Contains(enrollment.CircleId)
        select membership;

    private IQueryable<RecitationEntry> Visible(RecitationReader reader) => reader.Role switch
    {
        "SuperAdmin" => Entries,
        "MosqueAdmin" => Entries.Where(e => e.Context.IsMosqueActive && db.MosqueAdmins.Any(a =>
            a.UserId == reader.UserId && a.MosqueId == e.Context.MosqueId && a.EndedAt == null)),
        "Teacher" => Entries.Where(e => e.Context.IsMosqueActive &&
            (e.Context.TeacherUserId == reader.UserId || OwnCircles(reader.UserId).Contains(e.Context.CircleId) ||
                CurrentStudents(reader.UserId).Any(s => s.MosqueId == e.Context.MosqueId && s.StudentId == e.Context.StudentId))),
        "Student" => Entries.Where(e => e.Context.IsMosqueActive && e.Context.StudentUserId == reader.UserId),
        "Guardian" => Entries.Where(e => e.Context.IsMosqueActive && db.StudentGuardians.Any(l =>
            l.StudentId == e.Context.StudentId && l.EndedAt == null &&
            db.Guardians.Any(g => g.Id == l.GuardianId && g.UserId == reader.UserId))),
        _ => Entries.Where(_ => false)
    };

    public async Task<bool> HasReadContextAsync(RecitationReader reader, Guid mosqueId, Guid studentId, CancellationToken ct)
    {
        if (reader.Role == "Teacher")
            return await db.Mosques.AnyAsync(m => m.Id == mosqueId && m.IsActive &&
                    CurrentStudents(reader.UserId).Any(s => s.MosqueId == mosqueId && s.StudentId == studentId), ct) ||
                await Visible(reader).AnyAsync(e => e.Context.MosqueId == mosqueId && e.Context.StudentId == studentId, ct);
        if (reader.Role is not ("SuperAdmin" or "MosqueAdmin")) return false;
        return await db.StudentMosques.AnyAsync(s => s.StudentId == studentId && s.MosqueId == mosqueId &&
            db.Mosques.Any(m => m.Id == mosqueId && (reader.Role == "SuperAdmin" ||
                (m.IsActive && db.MosqueAdmins.Any(a => a.UserId == reader.UserId &&
                    a.MosqueId == m.Id && a.EndedAt == null)))), ct);
    }

    public Task<Guid?> OwnStudentIdAsync(Guid userId, CancellationToken ct) =>
        db.Students.Where(s => s.UserId == userId).Select(s => (Guid?)s.Id).SingleOrDefaultAsync(ct);

    public Task<RecitationContextData?> CurrentContextAsync(Guid mosqueId, Guid studentId, CancellationToken ct) =>
        Contexts.SingleOrDefaultAsync(c => c.MosqueId == mosqueId && c.StudentId == studentId &&
            c.EnrollmentEndedAt == null && c.AssignmentEndedAt == null &&
            c.MembershipEndedAt == null && c.MembershipStatus == 1, ct);

    public Task<RecitationEntry?> GetAsync(RecitationReader reader, Guid? mosqueId, Guid studentId,
        Guid id, bool includeDeleted, CancellationToken ct) =>
        Visible(reader).SingleOrDefaultAsync(e => e.Record.Id == id && e.Context.StudentId == studentId &&
            (!mosqueId.HasValue || e.Context.MosqueId == mosqueId.Value) &&
            (includeDeleted || e.Record.DeletedAt == null), ct);

    public async Task<RecitationPage> ListAsync(RecitationReader reader, Guid? mosqueId, Guid studentId,
        RecitationFilter filter, CancellationToken ct)
    {
        var query = Visible(reader).Where(e => e.Context.StudentId == studentId && e.Record.DeletedAt == null);
        if (mosqueId.HasValue) query = query.Where(e => e.Context.MosqueId == mosqueId.Value);
        if (filter.EnrollmentId.HasValue) query = query.Where(e => e.Record.StudentEnrollmentId == filter.EnrollmentId);
        if (filter.FromDate.HasValue) query = query.Where(e => e.Record.RecitationAt >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(e => e.Record.RecitationAt < filter.ToDate.Value);
        int count = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(e => e.Record.RecitationAt).ThenBy(e => e.Record.Id)
            .Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize)
            .Select(e => new RecitationSummary
            {
                Id = e.Record.Id, StudentId = e.Context.StudentId, StudentName = e.Context.StudentName,
                MosqueId = e.Context.MosqueId, CircleId = e.Context.CircleId, CircleName = e.Context.CircleName,
                EnrollmentId = e.Record.StudentEnrollmentId, AssignmentId = e.Record.CircleTeacherId,
                TeacherId = e.Context.TeacherId, TeacherName = e.Context.TeacherName,
                RecitationAt = e.Record.RecitationAt, JuzNumber = e.Record.JuzNumber,
                FromPage = e.Record.FromPage, ToPage = e.Record.ToPage, Version = e.Record.Version,
                EnrollmentEndedAt = e.Context.EnrollmentEndedAt, AssignmentEndedAt = e.Context.AssignmentEndedAt,
                MembershipEndedAt = e.Context.MembershipEndedAt, TeacherMembershipEndedAt = e.Context.TeacherMembershipEndedAt
            }).ToListAsync(ct);
        return new(rows, count);
    }

    public async Task LockRootsAsync(Guid mosqueId, Guid studentId, Guid circleId, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction == null) throw new InvalidOperationException("Recitation writes require a transaction.");
        await db.Database.ExecuteSqlAsync($"""SELECT "Id" FROM "Mosques" WHERE "Id" = {mosqueId} FOR UPDATE""", ct);
        await db.Database.ExecuteSqlAsync($"""SELECT "Id" FROM "Students" WHERE "Id" = {studentId} FOR UPDATE""", ct);
        await db.Database.ExecuteSqlAsync($"""SELECT "Id" FROM "Circles" WHERE "Id" = {circleId} AND "MosqueId" = {mosqueId} FOR UPDATE""", ct);
    }

    public async Task<RecitationRecord?> LockAsync(Guid id, CancellationToken ct) =>
        (await db.RecitationRecords.FromSql($"""
            SELECT r.*, r.xmin FROM "RecitationRecords" r WHERE r."Id" = {id} FOR UPDATE OF r
            """).ToListAsync(ct)).SingleOrDefault();

    public void Add(RecitationRecord record) => db.RecitationRecords.Add(record);
}
