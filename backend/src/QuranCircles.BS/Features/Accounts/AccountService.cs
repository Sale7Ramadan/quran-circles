using System.Net;
using Microsoft.AspNetCore.Identity;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Identity;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Accounts;

public sealed class AccountService(IAccountRepository users, ISessionRepository sessions, IUnitOfWork work,
    IAuditRepository audit, ICurrentUser current, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public Task<bool> BootstrapAsync(string username, string password, CancellationToken ct) =>
        work.ExecuteAsync(async () =>
        {
            await users.LockAssignmentsAsync(ct);
            if (await users.AnyUsersAsync(ct)) return false;

            var admin = new ApplicationUser
            {
                Id = Guid.NewGuid(), UserName = username, IsActive = true, CreatedAt = Now
            };
            Ensure(await users.CreateAsync(admin, password));
            Ensure(await users.AssignRoleAsync(admin, Roles.SuperAdmin));
            // Local provisioning has no pre-existing actor. This action identifies that exception.
            Append(admin.Id, admin.Id, AuditAction.InitialSuperAdminCreated, null,
                newValues: """{"role":"SuperAdmin","isActive":true,"source":"LocalBootstrap"}""");
            return true;
        }, ct);

    public Task ChangePasswordAsync(string oldPassword, string newPassword, IPAddress? ip, CancellationToken ct) =>
        work.ExecuteAsync(async () =>
        {
            var actor = current.Session;
            var user = await users.LockUserAsync(actor.UserId, ct);
            if (user == null || await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct) is null)
                throw new AccountException(AccountError.Unauthorized);

            user.UpdatedAt = Now;
            Ensure(await users.ChangePasswordAsync(user, oldPassword, newPassword));
            await sessions.RevokeAsync(user.Id, null, null, "PasswordChanged", Now, ct);
            Append(user.Id, user.Id, AuditAction.PasswordChanged, ip);
            return true;
        }, ct);

    public Task ResetPasswordAsync(Guid target, string password, IPAddress? ip, CancellationToken ct) =>
        AdministerAsync(target, null, password, ip, ct);

    public Task SetActiveAsync(Guid target, bool active, IPAddress? ip, CancellationToken ct) =>
        AdministerAsync(target, active, null, ip, ct);

    private Task AdministerAsync(Guid target, bool? active, string? password, IPAddress? ip, CancellationToken ct) =>
        work.ExecuteAsync(async () =>
        {
            // Serialize administrative changes, including concurrent attempts to disable the last admin.
            await users.LockAssignmentsAsync(ct);
            var actor = current.Session;
            await users.LockUserAsync(actor.UserId, ct);
            var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
                ?? throw new AccountException(AccountError.Unauthorized);
            // Mosque-scoped access requires membership evidence (M-02/M-03).
            if (live.Role != Roles.SuperAdmin) throw new AccountException(AccountError.Forbidden);
            // A signed-in admin must prove the current password to change their own credentials.
            if (active == null && actor.UserId == target) throw new AccountException(AccountError.Forbidden);
            var user = await users.LockUserAsync(target, ct) ?? throw new AccountException(AccountError.Missing);
            if (active == user.IsActive) return false;

            user.UpdatedAt = Now;
            if (active is bool enabled)
            {
                if (!enabled && await users.RoleAsync(target, ct) == Roles.SuperAdmin &&
                    !await users.HasOtherAdminAsync(target, ct))
                    throw new AccountException(AccountError.Conflict, "لا يمكن إيقاف آخر مدير نظام نشط.");

                Ensure(await users.SetActiveAsync(user, enabled));
                const string on = """{"isActive":true}""";
                const string off = """{"isActive":false}""";
                Append(actor.UserId, target, enabled ? AuditAction.AccountActivated : AuditAction.AccountDeactivated,
                    ip, enabled ? off : on, enabled ? on : off);
                if (enabled) return true;
            }
            else
            {
                Ensure(await users.ResetPasswordAsync(user, password!));
                Append(actor.UserId, target, AuditAction.PasswordReset, ip);
            }
            await sessions.RevokeAsync(target, null, null, active == false ? "Deactivated" : "PasswordReset", Now, ct);
            return true;
        }, ct);

    private void Append(Guid actor, Guid user, AuditAction action, IPAddress? ip,
        string? oldValues = null, string? newValues = null) =>
        audit.Append(new AuditLog
        {
            UserId = actor, EntityType = "User", EntityId = user.ToString(), Action = action,
            IpAddress = ip, OldValues = oldValues, NewValues = newValues, CreatedAt = Now
        });

    private static void Ensure(IdentityResult result)
    {
        if (result.Succeeded) return;
        throw result.Errors.First().Code switch
        {
            "PasswordCheckUnavailable" => new AccountException(AccountError.PasswordCheckUnavailable,
                "تعذّر فحص كلمة المرور حالياً. أعد المحاولة لاحقاً."),
            "CompromisedPassword" => new AccountException(AccountError.PasswordRejected,
                "كلمة المرور شائعة أو ظهرت في تسريب سابق. اختر كلمة أخرى."),
            "PasswordMismatch" => new AccountException(AccountError.PasswordRejected, "كلمة المرور الحالية غير صحيحة."),
            "PasswordTooShort" or "PasswordLength" => new AccountException(AccountError.PasswordRejected,
                "يجب أن يتراوح طول كلمة المرور بين 15 و128 حرفاً."),
            _ => new AccountException(AccountError.Conflict)
        };
    }
}
