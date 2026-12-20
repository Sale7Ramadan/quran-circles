using System.Net;
using System.Text.Json;
using static QuranCircles.BS.Features.Accounts.IdentityResultGuard;
using QuranCircles.BS.Features.Auth;
using QuranCircles.BS.Features.Circles;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Teachers;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Features.Guardians;
using QuranCircles.Data.Identity;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.BS.Features.Accounts;

public sealed class AccountService(IAccountRepository users, ISessionRepository sessions, IUnitOfWork work,
    IAuditRepository audit, ITeacherRepository teachers, IStudentRepository students,
    IGuardianRepository guardians, IMosqueRepository mosques,
    ICurrentUser current, TimeProvider clock, CircleLifecycle circleLifecycle)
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

    public Task<UserPhoneDetails> ChangePhoneAsync(string? version, string? phone, IPAddress? ip, CancellationToken ct) =>
        work.ExecuteAsync(async () =>
        {
            var actor = current.Session;
            var user = await users.LockUserAsync(actor.UserId, ct);
            var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
                ?? throw new AccountException(AccountError.Unauthorized);
            if (live.Role is not ("Teacher" or "Student" or "Guardian")) throw new AccountException(AccountError.Forbidden);
            if (user == null) throw new AccountException(AccountError.Unauthorized);
            if (!string.Equals(version, user.ConcurrencyStamp, StringComparison.Ordinal))
                throw new AccountException(AccountError.Conflict);
            var normalized = AccountPhone.Normalize(phone, required: live.Role == "Guardian");
            if (user.PhoneNumber == normalized) return new UserPhoneDetails(user.PhoneNumber, user.ConcurrencyStamp);
            var before = JsonSerializer.Serialize(new { phoneNumber = user.PhoneNumber });
            user.PhoneNumber = normalized;
            user.UpdatedAt = Now;
            Ensure(await users.UpdateAsync(user));
            Append(user.Id, user.Id, AuditAction.PhoneNumberChanged, ip, before,
                JsonSerializer.Serialize(new { phoneNumber = user.PhoneNumber }));
            return new UserPhoneDetails(user.PhoneNumber, user.ConcurrencyStamp);
        }, ct);

    private Task AdministerAsync(Guid target, bool? active, string? password, IPAddress? ip, CancellationToken ct) =>
        work.ExecuteAsync(async () =>
        {
            // Serialize administrative changes, including concurrent attempts to disable the last admin.
            await users.LockAssignmentsAsync(ct);
            var actor = current.Session;
            await users.LockUserAsync(actor.UserId, ct);
            var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
                ?? throw new AccountException(AccountError.Unauthorized);
            if (live.Role is not (Roles.SuperAdmin or "MosqueAdmin")) throw new AccountException(AccountError.Forbidden);
            // A signed-in admin must prove the current password to change their own credentials.
            if (active == null && actor.UserId == target) throw new AccountException(AccountError.Forbidden);
            var user = await users.LockUserAsync(target, ct);
            Guid? mosqueId = null;
            if (live.Role == "MosqueAdmin")
            {
                mosqueId = await ManagedAccountMosqueAsync(actor.UserId, target, ct)
                    ?? throw new AccountException(AccountError.Forbidden);
                if (await mosques.LockAsync(new MosqueScope(actor.UserId, false), mosqueId.Value, ct) is null ||
                    await ManagedAccountMosqueAsync(actor.UserId, target, ct) != mosqueId)
                    throw new AccountException(AccountError.Forbidden);
            }
            if (user == null) throw new AccountException(AccountError.Missing);
            if (active == user.IsActive) return false;

            user.UpdatedAt = Now;
            if (active is bool enabled)
            {
                if (!enabled && await users.RoleAsync(target, ct) == Roles.SuperAdmin &&
                    !await users.HasOtherAdminAsync(target, ct))
                    throw new AccountException(AccountError.Conflict, "لا يمكن إيقاف آخر مدير نظام نشط.");

                Ensure(await users.SetActiveAsync(user, enabled));
                if (!enabled && await users.RoleAsync(target, ct) == "Teacher")
                    await circleLifecycle.PauseForTeacherAccountAsync(target, mosqueId, actor.UserId, ip, ct);
                const string on = """{"isActive":true}""";
                const string off = """{"isActive":false}""";
                Append(actor.UserId, target, enabled ? AuditAction.AccountActivated : AuditAction.AccountDeactivated,
                    ip, enabled ? off : on, enabled ? on : off, mosqueId);
                if (enabled) return true;
            }
            else
            {
                Ensure(await users.ResetPasswordAsync(user, password!));
                Append(actor.UserId, target, AuditAction.PasswordReset, ip, mosqueId: mosqueId);
            }
            await sessions.RevokeAsync(target, null, null, active == false ? "Deactivated" : "PasswordReset", Now, ct);
            return true;
        }, ct);

    private async Task<Guid?> ManagedAccountMosqueAsync(Guid actorId, Guid target, CancellationToken ct) =>
        await teachers.ManagedAccountMosqueAsync(actorId, target, ct) ??
        await students.ManagedAccountMosqueAsync(actorId, target, ct) ??
        await guardians.ManagedAccountMosqueAsync(actorId, target, ct);

    private void Append(Guid actor, Guid user, AuditAction action, IPAddress? ip,
        string? oldValues = null, string? newValues = null, Guid? mosqueId = null) =>
        audit.Append(new AuditLog
        {
            UserId = actor, MosqueId = mosqueId, EntityType = "User", EntityId = user.ToString(), Action = action,
            IpAddress = ip, OldValues = oldValues, NewValues = newValues, CreatedAt = Now
        });

}
