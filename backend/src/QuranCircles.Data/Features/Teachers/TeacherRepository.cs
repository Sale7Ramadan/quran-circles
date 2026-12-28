using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Mosques.Models;
using QuranCircles.Data.Features.Teachers.Models;

namespace QuranCircles.Data.Features.Teachers;

internal sealed class TeacherRepository(QuranCirclesDbContext db) : ITeacherRepository
{
    private IQueryable<TeacherAccount> Accounts =>
        from teacher in db.Teachers
        join user in db.Users on teacher.UserId equals user.Id
        join link in db.UserRoles on user.Id equals link.UserId
        join role in db.Roles on link.RoleId equals role.Id
        where role.Name == "Teacher"
        select new TeacherAccount
        {
            Id = teacher.Id, UserId = user.Id, FullName = teacher.FullName, Gender = teacher.Gender,
            ProfileImagePath = teacher.ProfileImagePath, UserName = user.UserName!, PhoneNumber = user.PhoneNumber, IsActive = user.IsActive,
            CreatedAt = teacher.CreatedAt, UpdatedAt = user.UpdatedAt ?? teacher.UpdatedAt, Version = user.ConcurrencyStamp
        };

    private IQueryable<TeacherMosqueMembership> Memberships(MosqueScope scope, Guid mosqueId) =>
        db.TeacherMosques.AsNoTracking().Where(m => m.MosqueId == mosqueId &&
            db.Mosques.Any(mosque => mosque.Id == m.MosqueId && (scope.IsSuperAdmin ||
                (mosque.IsActive && db.MosqueAdmins.Any(a => a.MosqueId == mosque.Id &&
                    a.UserId == scope.UserId && a.EndedAt == null)))));

    private IQueryable<TeacherEntry> Visible(MosqueScope scope, Guid mosqueId) =>
        from membership in Memberships(scope, mosqueId)
        join account in Accounts on membership.TeacherId equals account.Id
        where membership.EndedAt == null
        select new TeacherEntry { Account = account, MembershipId = membership.Id, JoinedAt = membership.JoinedAt };

    public async Task<TeacherPage> ListAsync(MosqueScope scope, Guid mosqueId, int page, int pageSize,
        string? search, bool? isActive, TeacherGender? gender, string sortBy, bool descending, CancellationToken ct)
    {
        var query = Visible(scope, mosqueId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim();
            query = query.Where(t => t.Account.FullName.Contains(value));
        }
        if (isActive.HasValue) query = query.Where(t => t.Account.IsActive == isActive.Value);
        if (gender.HasValue) query = query.Where(t => t.Account.Gender == gender.Value);
        int total = await query.CountAsync(ct);
        IOrderedQueryable<TeacherEntry> ordered = (sortBy, descending) switch
        {
            ("fullName", false) => query.OrderBy(t => t.Account.FullName),
            ("fullName", true) => query.OrderByDescending(t => t.Account.FullName),
            ("createdAt", false) => query.OrderBy(t => t.Account.CreatedAt),
            _ => query.OrderByDescending(t => t.Account.CreatedAt)
        };
        var items = await ordered.ThenBy(t => t.Account.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new TeacherPage(items, total);
    }

    public Task<TeacherEntry?> GetAsync(MosqueScope scope, Guid mosqueId, Guid teacherId, CancellationToken ct) =>
        Visible(scope, mosqueId).SingleOrDefaultAsync(t => t.Account.Id == teacherId, ct);

    public Task<TeacherAccount?> GetByUserAsync(Guid userId, CancellationToken ct) =>
        Accounts.SingleOrDefaultAsync(t => t.UserId == userId, ct);

    public async Task<Teacher?> LockAsync(Guid teacherId, CancellationToken ct) =>
        (await db.Teachers.FromSql($"""
            SELECT t.*, t.xmin FROM "Teachers" t WHERE t."Id" = {teacherId} FOR UPDATE OF t
            """).ToListAsync(ct)).SingleOrDefault();

    public Task<bool> HasMembershipAsync(Guid mosqueId, Guid teacherId, CancellationToken ct) =>
        db.TeacherMosques.AnyAsync(m => m.MosqueId == mosqueId && m.TeacherId == teacherId && m.EndedAt == null, ct);

    public Task<TeacherMembershipRecord?> GetMembershipAsync(MosqueScope scope, Guid mosqueId,
        Guid teacherId, Guid membershipId, CancellationToken ct) =>
        (from membership in Memberships(scope, mosqueId)
         join teacher in db.Teachers on membership.TeacherId equals teacher.Id
         where membership.Id == membershipId && teacher.Id == teacherId
         select new TeacherMembershipRecord(membership, teacher.UserId)).SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<TeacherMosqueItem>> ListMosquesAsync(Guid userId, CancellationToken ct) =>
        await (from membership in db.TeacherMosques.AsNoTracking()
               join teacher in db.Teachers on membership.TeacherId equals teacher.Id
               join mosque in db.Mosques on membership.MosqueId equals mosque.Id
               where teacher.UserId == userId
               orderby membership.JoinedAt descending, membership.Id
               select new TeacherMosqueItem(membership.Id, mosque.Id, mosque.Name,
                   mosque.IsActive, membership.JoinedAt, membership.EndedAt)).ToListAsync(ct);

    // Count every unended membership, including an inactive mosque, before granting local account control.
    public Task<Guid?> ManagedAccountMosqueAsync(Guid actorId, Guid userId, CancellationToken ct) =>
        (from teacher in db.Teachers
         join link in db.UserRoles on teacher.UserId equals link.UserId
         join role in db.Roles on link.RoleId equals role.Id
         join membership in db.TeacherMosques on teacher.Id equals membership.TeacherId
         join mosque in db.Mosques on membership.MosqueId equals mosque.Id
         where teacher.UserId == userId && role.Name == "Teacher" && membership.EndedAt == null &&
             db.TeacherMosques.Count(m => m.TeacherId == teacher.Id && m.EndedAt == null) == 1 &&
             mosque.IsActive && db.MosqueAdmins.Any(a => a.UserId == actorId &&
                 a.MosqueId == mosque.Id && a.EndedAt == null)
         select (Guid?)mosque.Id).SingleOrDefaultAsync(ct);

    public Task<bool> UsesPhotoAsync(string key, CancellationToken ct) =>
        db.Teachers.AnyAsync(t => t.ProfileImagePath == key, ct);

    public void Add(Teacher teacher) => db.Teachers.Add(teacher);
    public void AddMembership(TeacherMosqueMembership membership) => db.TeacherMosques.Add(membership);

    public void EndMembership(TeacherMosqueMembership membership, Guid actorId, DateTime endedAt)
    {
        db.TeacherMosques.Attach(membership);
        membership.EndedAt = endedAt;
        membership.EndedByUserId = actorId;
    }
}
