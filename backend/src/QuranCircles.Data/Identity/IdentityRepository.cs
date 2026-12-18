using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Identity;

public interface IIdentityRepository
{
    Task<bool> AnyUsersAsync(CancellationToken ct);
    Task LockAssignmentsAsync(CancellationToken ct);
    Task<ApplicationUser?> LockLoginAsync(string name, CancellationToken ct);
    Task<ApplicationUser?> LockUserAsync(Guid id, CancellationToken ct);
    Task<string?> RoleAsync(Guid userId, CancellationToken ct);
    Task<bool> HasOtherAdminAsync(Guid id, CancellationToken ct);
    Task<IdentityResult> CreateAsync(ApplicationUser user, string password);
    Task<IdentityResult> AssignRoleAsync(ApplicationUser user, string role);
    Task<bool> CheckLoginAsync(ApplicationUser? user, string password);
    Task<IdentityResult> ChangePasswordAsync(ApplicationUser user, string current, string password);
    Task<IdentityResult> ResetPasswordAsync(ApplicationUser user, string password);
    Task<IdentityResult> SetActiveAsync(ApplicationUser user, bool active);
}

internal sealed class IdentityRepository(QuranCirclesDbContext db, UserManager<ApplicationUser> manager)
    : IIdentityRepository
{
    public Task<bool> AnyUsersAsync(CancellationToken ct) => db.Users.AnyAsync(ct);

    public Task LockAssignmentsAsync(CancellationToken ct) =>
        db.Database.ExecuteSqlRawAsync("LOCK TABLE \"AspNetUserRoles\" IN SHARE ROW EXCLUSIVE MODE", ct);

    public async Task<ApplicationUser?> LockLoginAsync(string name, CancellationToken ct)
    {
        var normalized = manager.NormalizeName(name);
        return (await db.Users.FromSql($"""
            SELECT * FROM "AspNetUsers" WHERE "NormalizedUserName" = {normalized} FOR UPDATE
            """).ToListAsync(ct)).SingleOrDefault();
    }

    public async Task<ApplicationUser?> LockUserAsync(Guid id, CancellationToken ct) =>
        (await db.Users.FromSql($"""
            SELECT * FROM "AspNetUsers" WHERE "Id" = {id} FOR UPDATE
            """).ToListAsync(ct)).SingleOrDefault();

    public Task<string?> RoleAsync(Guid userId, CancellationToken ct) =>
        (from link in db.UserRoles
         join role in db.Roles on link.RoleId equals role.Id
         where link.UserId == userId
         select role.Name).SingleOrDefaultAsync(ct);

    public Task<bool> HasOtherAdminAsync(Guid id, CancellationToken ct) =>
        (from user in db.Users
         join link in db.UserRoles on user.Id equals link.UserId
         join role in db.Roles on link.RoleId equals role.Id
         where user.Id != id && user.IsActive && role.Name == "SuperAdmin"
         select user.Id).AnyAsync(ct);

    public Task<IdentityResult> CreateAsync(ApplicationUser user, string password) =>
        manager.CreateAsync(user, password);

    public Task<IdentityResult> AssignRoleAsync(ApplicationUser user, string role) =>
        manager.AddToRoleAsync(user, role);

    public async Task<bool> CheckLoginAsync(ApplicationUser? user, string password)
    {
        if (user is null || !user.IsActive || await manager.IsLockedOutAsync(user))
        {
            // Perform comparable password hashing work for unknown and disabled accounts.
            manager.PasswordHasher.HashPassword(new ApplicationUser { CreatedAt = DateTime.UtcNow }, password);
            return false;
        }

        if (!await manager.CheckPasswordAsync(user, password))
        {
            if (!(await manager.AccessFailedAsync(user)).Succeeded)
                throw new InvalidOperationException("Could not record login failure.");
            return false;
        }

        return (await manager.ResetAccessFailedCountAsync(user)).Succeeded;
    }

    public Task<IdentityResult> ChangePasswordAsync(ApplicationUser user, string current, string password) =>
        manager.ChangePasswordAsync(user, current, password);

    public async Task<IdentityResult> ResetPasswordAsync(ApplicationUser user, string password)
    {
        var token = await manager.GeneratePasswordResetTokenAsync(user);
        var reset = await manager.ResetPasswordAsync(user, token, password);
        if (!reset.Succeeded) return reset;

        user.LockoutEnd = null;
        return await manager.ResetAccessFailedCountAsync(user);
    }

    public Task<IdentityResult> SetActiveAsync(ApplicationUser user, bool active)
    {
        user.IsActive = active;
        return manager.UpdateAsync(user);
    }
}
