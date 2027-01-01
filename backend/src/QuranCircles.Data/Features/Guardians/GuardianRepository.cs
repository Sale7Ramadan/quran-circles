using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Guardians.Models;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.Guardians;

internal sealed class GuardianRepository(QuranCirclesDbContext db) : IGuardianRepository
{
    private IQueryable<GuardianAccount> Accounts =>
        from guardian in db.Guardians
        join user in db.Users on guardian.UserId equals user.Id
        join link in db.UserRoles on user.Id equals link.UserId
        join role in db.Roles on link.RoleId equals role.Id
        where role.Name == "Guardian"
        select new GuardianAccount
        {
            Id = guardian.Id, UserId = user.Id, UserName = user.UserName!, FullName = guardian.FullName,
            PhoneNumber = user.PhoneNumber, IsActive = user.IsActive, CreatedAt = guardian.CreatedAt,
            UpdatedAt = user.UpdatedAt ?? guardian.UpdatedAt, Version = user.ConcurrencyStamp
        };

    private IQueryable<GuardianAccount> Visible(MosqueScope scope, Guid mosqueId, bool knownAccount = false) =>
        Accounts.Where(g => db.Mosques.Any(m => m.Id == mosqueId && (scope.IsSuperAdmin ||
            (m.IsActive && db.MosqueAdmins.Any(a => a.MosqueId == m.Id &&
                a.UserId == scope.UserId && a.EndedAt == null)))) &&
            ((knownAccount && scope.IsSuperAdmin) || db.StudentGuardians.Any(l =>
                l.GuardianId == g.Id && l.EndedAt == null && db.StudentMosques.Any(m =>
                    m.StudentId == l.StudentId && m.MosqueId == mosqueId && m.EndedAt == null))));

    private IQueryable<GuardianChild> Children =>
        from link in db.StudentGuardians
        join guardian in db.Guardians on link.GuardianId equals guardian.Id
        join student in db.Students on link.StudentId equals student.Id
        join childRole in db.UserRoles on student.UserId equals childRole.UserId
        join role in db.Roles on childRole.RoleId equals role.Id
        join membership in db.StudentMosques on student.Id equals membership.StudentId
        join mosque in db.Mosques on membership.MosqueId equals mosque.Id
        join level in db.EducationLevels on student.EducationLevelId equals level.Id
        join currentEnrollment in db.StudentEnrollments.Where(e => e.EndedAt == null)
            on membership.Id equals currentEnrollment.StudentMosqueId into enrolled
        from enrollment in enrolled.DefaultIfEmpty()
        join currentCircle in db.Circles on enrollment.CircleId equals currentCircle.Id into circles
        from circle in circles.DefaultIfEmpty()
        where link.EndedAt == null && role.Name == "Student" &&
            membership.Id == db.StudentMosques.Where(m => m.StudentId == student.Id)
                .OrderByDescending(m => m.JoinedAt).ThenByDescending(m => m.Id).Select(m => m.Id).First()
        select new GuardianChild
        {
            Id = student.Id, GuardianId = guardian.Id, GuardianUserId = guardian.UserId,
            LinkId = link.Id, LinkedAt = link.LinkedAt, FullName = student.FullName,
            Gender = (short)student.Gender, BirthYear = student.BirthYear, Country = student.Country,
            EducationLevelName = level.Name, MosqueId = mosque.Id, MosqueName = mosque.Name, IsMosqueActive = mosque.IsActive,
            MembershipId = membership.Id, Status = (short)membership.Status,
            CircleId = membership.EndedAt == null && circle != null ? circle.Id : null,
            CircleName = membership.EndedAt == null && circle != null ? circle.Name : null,
            IsCircleActive = membership.EndedAt == null && circle != null ? circle.IsActive : null
        };

    public async Task<GuardianPage> ListAsync(MosqueScope scope, Guid mosqueId, int page, int pageSize,
        string? search, bool? isActive, string sortBy, bool descending, CancellationToken ct)
    {
        var query = Visible(scope, mosqueId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim();
            var userName = value.ToLowerInvariant();
            query = query.Where(g => g.FullName.Contains(value) || g.UserName.ToLower().Contains(userName));
        }
        if (isActive.HasValue) query = query.Where(g => g.IsActive == isActive.Value);
        int total = await query.CountAsync(ct);
        IOrderedQueryable<GuardianAccount> ordered = (sortBy, descending) switch
        {
            ("fullName", false) => query.OrderBy(g => g.FullName),
            ("fullName", true) => query.OrderByDescending(g => g.FullName),
            ("createdAt", false) => query.OrderBy(g => g.CreatedAt),
            _ => query.OrderByDescending(g => g.CreatedAt)
        };
        var items = await ordered.ThenBy(g => g.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new GuardianPage(items, total);
    }

    public Task<GuardianAccount?> GetAsync(MosqueScope scope, Guid mosqueId, Guid guardianId, CancellationToken ct) =>
        Visible(scope, mosqueId, knownAccount: true).SingleOrDefaultAsync(g => g.Id == guardianId, ct);

    public Task<GuardianAccount?> GetByUserAsync(Guid userId, CancellationToken ct) =>
        Accounts.SingleOrDefaultAsync(g => g.UserId == userId, ct);

    public async Task<Guardian?> LockAsync(Guid guardianId, CancellationToken ct) =>
        (await db.Guardians.FromSql($"""
            SELECT g.*, g.xmin FROM "Guardians" g WHERE g."Id" = {guardianId} FOR UPDATE OF g
            """).ToListAsync(ct)).SingleOrDefault();

    public Task<Guid?> ManagedAccountMosqueAsync(Guid actorId, Guid userId, CancellationToken ct) =>
        (from guardian in db.Guardians
         join link in db.UserRoles on guardian.UserId equals link.UserId
         join role in db.Roles on link.RoleId equals role.Id
         join relation in db.StudentGuardians on guardian.Id equals relation.GuardianId
         join membership in db.StudentMosques on relation.StudentId equals membership.StudentId
         join mosque in db.Mosques on membership.MosqueId equals mosque.Id
         where guardian.UserId == userId && role.Name == "Guardian" && mosque.IsActive &&
             relation.EndedAt == null && membership.EndedAt == null &&
             db.StudentGuardians.Where(l => l.GuardianId == guardian.Id && l.EndedAt == null)
                 .Join(db.StudentMosques.Where(m => m.EndedAt == null),
                     l => l.StudentId, m => m.StudentId, (l, m) => m.MosqueId).Distinct().Count() == 1 &&
             db.MosqueAdmins.Any(a => a.UserId == actorId && a.MosqueId == mosque.Id && a.EndedAt == null)
         select (Guid?)mosque.Id).Distinct().SingleOrDefaultAsync(ct);

    public Task<GuardianChildPage> ChildrenAsync(MosqueScope scope, Guid mosqueId, Guid guardianId,
        int page, int pageSize, CancellationToken ct) =>
        ChildPageAsync(Children.Where(c => c.GuardianId == guardianId && c.MosqueId == mosqueId &&
            c.Status == 1 && db.Mosques.Any(m => m.Id == mosqueId && (scope.IsSuperAdmin ||
                (m.IsActive && db.MosqueAdmins.Any(a => a.MosqueId == m.Id &&
                    a.UserId == scope.UserId && a.EndedAt == null))))), page, pageSize, ct);

    public Task<GuardianChildPage> OwnChildrenAsync(Guid userId, int page, int pageSize, CancellationToken ct) =>
        ChildPageAsync(Children.Where(c => c.GuardianUserId == userId && c.IsMosqueActive), page, pageSize, ct);

    public Task<GuardianChild?> OwnChildAsync(Guid userId, Guid studentId, CancellationToken ct) =>
        Children.SingleOrDefaultAsync(c => c.GuardianUserId == userId && c.Id == studentId && c.IsMosqueActive, ct);

    private static async Task<GuardianChildPage> ChildPageAsync(IQueryable<GuardianChild> query,
        int page, int pageSize, CancellationToken ct)
    {
        int total = await query.CountAsync(ct);
        var items = await query.OrderBy(c => c.FullName).ThenBy(c => c.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new GuardianChildPage(items, total);
    }

    public Task<StudentGuardianLink?> CurrentLinkAsync(Guid studentId, CancellationToken ct) =>
        db.StudentGuardians.AsNoTracking().SingleOrDefaultAsync(l => l.StudentId == studentId && l.EndedAt == null, ct);

    public Task<Guid?> UserIdAsync(Guid guardianId, CancellationToken ct) =>
        db.Guardians.Where(g => g.Id == guardianId).Select(g => (Guid?)g.UserId).SingleOrDefaultAsync(ct);

    public Task<StudentGuardianLink?> LinkAsync(Guid studentId, Guid linkId, CancellationToken ct) =>
        db.StudentGuardians.AsNoTracking().SingleOrDefaultAsync(l => l.StudentId == studentId && l.Id == linkId, ct);

    public void Add(Guardian guardian) => db.Guardians.Add(guardian);
    public void AddLink(StudentGuardianLink link) => db.StudentGuardians.Add(link);

    public void EndLink(StudentGuardianLink link, DateTime endedAt)
    {
        db.StudentGuardians.Attach(link);
        link.EndedAt = endedAt;
    }
}
