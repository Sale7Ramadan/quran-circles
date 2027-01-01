using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Education;

internal sealed class StudentEducationRepository(QuranCirclesDbContext db, EducationQueries queries) : IStudentEducationRepository
{
    public async Task<IReadOnlyList<ContactNumber>> ContactsAsync(EducationReader reader, Guid mosqueId,
        Guid studentId, CancellationToken ct)
    {
        // Historical read rights never grant contact rights. Check both sides in the same SQL statement.
        var current = queries.Contexts.Where(c => c.StudentId == studentId && c.MosqueId == mosqueId &&
            c.IsMosqueActive && c.IsCircleActive && c.IsStudentActive && c.IsStudentRole &&
            c.MembershipEndedAt == null && c.MembershipStatus == 1 && c.EnrollmentEndedAt == null &&
            c.AssignmentEndedAt == null && c.TeacherMembershipEndedAt == null && c.IsTeacherActive && c.IsTeacherRole);
        var family = from link in db.StudentGuardians
                     join g in db.Guardians on link.GuardianId equals g.Id
                     join u in db.Users on g.UserId equals u.Id
                     where link.StudentId == studentId && link.EndedAt == null && u.IsActive &&
                         db.UserRoles.Any(l => l.UserId == u.Id && db.Roles.Any(r => r.Id == l.RoleId && r.Name == "Guardian"))
                     select u;
        if (reader.Role == "Teacher")
            return await family.Where(u => u.PhoneNumber != null && current.Any(c => c.TeacherUserId == reader.UserId))
                .Select(u => new ContactNumber("Guardian", u.PhoneNumber!)).ToListAsync(ct);

        if (reader.Role != "Guardian") return [];
        var authorized = from m in db.StudentMosques
                         join mosque in db.Mosques on m.MosqueId equals mosque.Id
                         join student in db.Students on m.StudentId equals student.Id
                         where m.StudentId == studentId && m.MosqueId == mosqueId && m.EndedAt == null &&
                             (short)m.Status == 1 && mosque.IsActive && db.Users.Any(u => u.Id == student.UserId && u.IsActive) &&
                             family.Any(u => u.Id == reader.UserId)
                         select m.Id;
        var teachers = from c in current select new { Id = c.TeacherUserId, Role = "Teacher" };
        var admins = from a in db.MosqueAdmins
                     where a.MosqueId == mosqueId && a.EndedAt == null
                     select new { Id = a.UserId, Role = "MosqueAdmin" };
        return await (from contact in teachers.Concat(admins)
                      join u in db.Users on contact.Id equals u.Id
                      where authorized.Any() && u.IsActive && u.PhoneNumber != null &&
                          db.UserRoles.Any(l => l.UserId == u.Id && db.Roles.Any(r => r.Id == l.RoleId && r.Name == contact.Role))
                      select new ContactNumber(contact.Role, u.PhoneNumber!)).ToListAsync(ct);
    }

    // Kind 1 = recitation, 2 = revision, 3 = homework. These are query labels, not persisted enums.
    private IQueryable<EducationRange> Ranges(EducationReader reader, Guid? mosqueId, Guid studentId, bool includeDeleted)
    {
        var contexts = queries.VisibleContexts(reader).Where(c => c.StudentId == studentId &&
            (!mosqueId.HasValue || c.MosqueId == mosqueId.Value));
        var recitations = from r in db.RecitationRecords.AsNoTracking()
            join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = r.CircleTeacherId }
                equals new { c.EnrollmentId, c.AssignmentId }
            where includeDeleted || r.DeletedAt == null
            select new EducationRange { Kind = 1, CountsPages = r.Rating >= 1 && r.Rating <= 3,
                EnrollmentId = r.StudentEnrollmentId,
                OccurredAt = r.RecitationAt, FromPage = r.FromPage, ToPage = r.ToPage };
        var revisions = from r in db.RevisionRecords.AsNoTracking()
            join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = r.CircleTeacherId }
                equals new { c.EnrollmentId, c.AssignmentId }
            where includeDeleted || r.DeletedAt == null
            select new EducationRange { Kind = 2, CountsPages = true, EnrollmentId = r.StudentEnrollmentId,
                OccurredAt = r.RevisionAt, FromPage = r.FromPage, ToPage = r.ToPage };
        var homeworks = from r in db.HomeworkRecords.AsNoTracking()
            join c in contexts on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = r.CircleTeacherId }
                equals new { c.EnrollmentId, c.AssignmentId }
            where includeDeleted || r.DeletedAt == null
            select new EducationRange { Kind = 3, CountsPages = true, EnrollmentId = r.StudentEnrollmentId,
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
            g.LongCount(), g.Sum(r => r.CountsPages ? (long)r.ToPage - r.FromPage + 1 : 0),
            g.Key == 3 ? 0 : pages.Count(p => rows.Any(r => r.Kind == g.Key && r.CountsPages && r.FromPage <= p && r.ToPage >= p))))
            .ToListAsync(ct);
    }
}
