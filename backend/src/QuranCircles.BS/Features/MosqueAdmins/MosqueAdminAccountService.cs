using System.Net;
using System.Text.Json;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.MosqueAdmins;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Identity;
using QuranCircles.Data.Persistence;
using static QuranCircles.BS.Features.Accounts.IdentityResultGuard;
using QuranCircles.Data.Features.MosqueAdmins.Models;

namespace QuranCircles.BS.Features.MosqueAdmins;

public sealed class MosqueAdminAccountService(IMosqueAdminRepository admins, IAccountRepository users,
    ISessionRepository sessions, IUnitOfWork work, IAuditRepository audit,
    ICurrentUser current, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<MosqueAdminListResponse> ListAsync(int page, int pageSize, string? search,
        bool? active, string sortBy, bool descending, CancellationToken ct)
    {
        RequireSuperAdmin(current.Session.Role);
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue ||
            sortBy is not ("userName" or "createdAt")) throw new AccountException(AccountError.InvalidInput);

        var result = await admins.ListAccountsAsync(page, pageSize, search, active, sortBy, descending, ct);
        int pages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
        return new MosqueAdminListResponse(result.Items.Select(Details).ToArray(), page, pageSize,
            result.TotalCount, pages, page < pages, page > 1);
    }

    public async Task<MosqueAdminDetails> GetAsync(Guid userId, CancellationToken ct)
    {
        RequireSuperAdmin(current.Session.Role);
        return Details(await admins.GetAccountAsync(userId, ct)
            ?? throw new AccountException(AccountError.Missing));
    }

    public Task<MosqueAdminDetails> CreateAsync(string userName, string password, string? phone,
        IPAddress? ip, CancellationToken ct) => work.ExecuteAsync(async () =>
        {
            var actor = await LockActorAsync(ct);
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(), UserName = userName, PhoneNumber = Phone(phone),
                IsActive = true, CreatedAt = Now
            };
            Ensure(await users.CreateAsync(user, password));
            Ensure(await users.AssignRoleAsync(user, "MosqueAdmin"));
            Append(actor, user.Id, AuditAction.MosqueAdminCreated, ip, null,
                new Dictionary<string, object?>
                {
                    ["userName"] = user.UserName, ["phoneNumber"] = user.PhoneNumber,
                    ["isActive"] = true, ["role"] = "MosqueAdmin"
                });
            await work.SaveChangesAsync(ct);
            return Details(user);
        }, ct);

    public Task<MosqueAdminDetails> PatchAsync(Guid userId, string? version,
        IReadOnlyDictionary<string, string?> changes, IPAddress? ip, CancellationToken ct) =>
        work.ExecuteAsync(async () =>
        {
            var actor = await LockActorAsync(ct);
            var user = await users.LockUserAsync(userId, ct) ?? throw new AccountException(AccountError.Missing);
            if (await users.RoleAsync(userId, ct) != "MosqueAdmin") throw new AccountException(AccountError.Missing);
            if (!string.Equals(user.ConcurrencyStamp, version, StringComparison.Ordinal))
                throw new AccountException(AccountError.Conflict);

            var before = new Dictionary<string, object?>();
            var after = new Dictionary<string, object?>();
            foreach (var (field, value) in changes)
            {
                string? oldValue = field switch
                {
                    "userName" => user.UserName,
                    "phoneNumber" => user.PhoneNumber,
                    _ => throw new AccountException(AccountError.InvalidInput)
                };
                string? newValue = field == "phoneNumber" ? Phone(value) : value;
                if (oldValue == newValue) continue;
                before[field] = oldValue;
                after[field] = newValue;
                if (field == "userName") user.UserName = newValue;
                else user.PhoneNumber = newValue;
            }
            if (after.Count == 0) return Details(user);

            user.UpdatedAt = Now;
            Ensure(await users.UpdateAsync(user));
            if (after.ContainsKey("userName"))
                await sessions.RevokeAsync(user.Id, null, null, "UserNameChanged", Now, ct);
            Append(actor, user.Id, AuditAction.MosqueAdminUpdated, ip, before, after);
            await work.SaveChangesAsync(ct);
            return Details(user);
        }, ct);

    private async Task<Guid> LockActorAsync(CancellationToken ct)
    {
        // Shared order with account administration, followed by actor, target and mosque locks.
        await users.LockAssignmentsAsync(ct);
        var actor = current.Session;
        await users.LockUserAsync(actor.UserId, ct);
        var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        RequireSuperAdmin(live.Role);
        return live.UserId;
    }

    private static void RequireSuperAdmin(string role)
    {
        if (role != Roles.SuperAdmin) throw new AccountException(AccountError.Forbidden);
    }

    private static string? Phone(string? phone) => string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();

    private void Append(Guid actor, Guid userId, AuditAction action, IPAddress? ip,
        Dictionary<string, object?>? before, Dictionary<string, object?> after) =>
        audit.Append(new AuditLog
        {
            UserId = actor, EntityType = "User", EntityId = userId.ToString(),
            Action = action, OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = JsonSerializer.Serialize(after), CreatedAt = Now, IpAddress = ip
        });

    private static MosqueAdminDetails Details(MosqueAdminAccount user) =>
        new(user.Id, user.UserName, user.PhoneNumber, user.IsActive, user.CreatedAt, user.UpdatedAt, user.Version);

    private static MosqueAdminDetails Details(ApplicationUser user) =>
        new(user.Id, user.UserName!, user.PhoneNumber, user.IsActive, user.CreatedAt, user.UpdatedAt, user.ConcurrencyStamp);
}
