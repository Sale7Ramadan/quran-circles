using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Identity;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.MosqueAdmins.Models;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.MosqueAdmins;

internal sealed class MosqueAdminRepository(QuranCirclesDbContext db) : IMosqueAdminRepository
{
    private IQueryable<ApplicationUser> Accounts =>
        from user in db.Users
        join link in db.UserRoles on user.Id equals link.UserId
        join role in db.Roles on link.RoleId equals role.Id
        where role.Name == "MosqueAdmin"
        select user;

    public async Task<MosqueAdminAccountPage> ListAccountsAsync(int page, int pageSize, string? search,
        bool? isActive, string sortBy, bool descending, CancellationToken ct)
    {
        var query = Accounts.AsNoTracking();
        if (isActive.HasValue) query = query.Where(u => u.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalized = search.Trim().ToUpperInvariant();
            query = query.Where(u => u.NormalizedUserName!.Contains(normalized));
        }
        int total = await query.CountAsync(ct);
        IOrderedQueryable<ApplicationUser> ordered = (sortBy, descending) switch
        {
            ("userName", false) => query.OrderBy(u => u.NormalizedUserName),
            ("userName", true) => query.OrderByDescending(u => u.NormalizedUserName),
            ("createdAt", false) => query.OrderBy(u => u.CreatedAt),
            _ => query.OrderByDescending(u => u.CreatedAt)
        };
        var items = await ordered.ThenBy(u => u.Id).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(u => new MosqueAdminAccount(u.Id, u.UserName!, u.PhoneNumber, u.IsActive,
                u.CreatedAt, u.UpdatedAt, u.ConcurrencyStamp)).ToListAsync(ct);
        return new MosqueAdminAccountPage(items, total);
    }

    public Task<MosqueAdminAccount?> GetAccountAsync(Guid userId, CancellationToken ct) =>
        Accounts.AsNoTracking().Where(u => u.Id == userId)
            .Select(u => new MosqueAdminAccount(u.Id, u.UserName!, u.PhoneNumber, u.IsActive,
                u.CreatedAt, u.UpdatedAt, u.ConcurrencyStamp)).SingleOrDefaultAsync(ct);

    public async Task<MosqueAdminAssignmentPage> ListAssignmentsAsync(MosqueScope scope, Guid mosqueId,
        int page, int pageSize, CancellationToken ct)
    {
        var query = db.MosqueAdmins.AsNoTracking().Where(a => a.MosqueId == mosqueId && a.EndedAt == null
            && db.Mosques.Any(m => m.Id == a.MosqueId && (scope.IsSuperAdmin ||
                (m.IsActive && db.MosqueAdmins.Any(own => own.MosqueId == m.Id &&
                    own.UserId == scope.UserId && own.EndedAt == null)))));
        int total = await query.CountAsync(ct);
        var items = await (from assignment in query
                           join user in db.Users on assignment.UserId equals user.Id
                           orderby assignment.AssignedAt descending, assignment.Id
                           select new MosqueAdminAssignmentItem(assignment.Id, user.Id, user.UserName!,
                               user.IsActive, assignment.AssignedAt))
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new MosqueAdminAssignmentPage(items, total);
    }

    public Task<MosqueAdminAssignment?> GetAssignmentAsync(Guid mosqueId, Guid assignmentId, CancellationToken ct) =>
        db.MosqueAdmins.AsNoTracking().SingleOrDefaultAsync(a => a.MosqueId == mosqueId && a.Id == assignmentId, ct);

    public Task<bool> HasActiveAssignmentAsync(Guid mosqueId, Guid userId, CancellationToken ct) =>
        db.MosqueAdmins.AnyAsync(a => a.MosqueId == mosqueId && a.UserId == userId && a.EndedAt == null, ct);

    public void Add(MosqueAdminAssignment assignment) => db.MosqueAdmins.Add(assignment);

    public void End(MosqueAdminAssignment assignment, DateTime endedAt)
    {
        db.MosqueAdmins.Attach(assignment);
        assignment.EndedAt = endedAt;
    }
}
