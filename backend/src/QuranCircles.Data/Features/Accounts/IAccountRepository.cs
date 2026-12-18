using Microsoft.AspNetCore.Identity;
using QuranCircles.Data.Identity;

namespace QuranCircles.Data.Features.Accounts;

public interface IAccountRepository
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
    Task<IdentityResult> UpdateAsync(ApplicationUser user);
}
