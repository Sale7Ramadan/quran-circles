using System.Net;
using System.Text.Json;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Guardians;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Identity;
using QuranCircles.Data.Persistence;
using static QuranCircles.BS.Features.Accounts.IdentityResultGuard;

namespace QuranCircles.BS.Features.Guardians;

public sealed class GuardianService(IGuardianRepository guardians, IAccountRepository users,
    ISessionRepository sessions, GuardianAccess access, IAuditRepository audit,
    IUnitOfWork work, ICurrentUser current, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<GuardianListResponse> ListAsync(Guid mosqueId, int page, int pageSize,
        string? search, bool? isActive, string sortBy, bool descending, CancellationToken ct)
    {
        GuardianAccess.Page(page, pageSize);
        if (sortBy is not ("fullName" or "createdAt")) throw new GuardianException(GuardianError.InvalidInput);
        var scope = access.Scope();
        await access.CheckMosqueAsync(scope, mosqueId, ct);
        var result = await guardians.ListAsync(scope, mosqueId, page, pageSize,
            search, isActive, sortBy, descending, ct);
        int pages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
        return new(result.Items.Select(GuardianMapping.Details).ToArray(), page, pageSize,
            result.TotalCount, pages, page < pages, page > 1);
    }

    public async Task<GuardianDetails> GetAsync(Guid mosqueId, Guid guardianId, CancellationToken ct) =>
        GuardianMapping.Details(await guardians.GetAsync(access.Scope(), mosqueId, guardianId, ct)
            ?? throw new GuardianException(GuardianError.Missing));

    public async Task<GuardianDetails> ProfileAsync(CancellationToken ct)
    {
        RequireGuardian();
        return GuardianMapping.Details(await guardians.GetByUserAsync(current.Session.UserId, ct)
            ?? throw new GuardianException(GuardianError.Missing));
    }

    public async Task<GuardianChildrenResponse> ChildrenAsync(Guid mosqueId, Guid guardianId,
        int page, int pageSize, CancellationToken ct)
    {
        GuardianAccess.Page(page, pageSize);
        var scope = access.Scope();
        if (await guardians.GetAsync(scope, mosqueId, guardianId, ct) is null)
            throw new GuardianException(GuardianError.Missing);
        return GuardianMapping.Children(await guardians.ChildrenAsync(scope, mosqueId, guardianId,
            page, pageSize, ct), page, pageSize);
    }

    public async Task<GuardianChildrenResponse> MyChildrenAsync(int page, int pageSize, CancellationToken ct)
    {
        RequireGuardian();
        GuardianAccess.Page(page, pageSize);
        return GuardianMapping.Children(await guardians.OwnChildrenAsync(current.Session.UserId,
            page, pageSize, ct), page, pageSize);
    }

    public async Task<GuardianChildDetails> MyChildAsync(Guid studentId, CancellationToken ct)
    {
        RequireGuardian();
        return GuardianMapping.Child(await guardians.OwnChildAsync(current.Session.UserId, studentId, ct)
            ?? throw new GuardianException(GuardianError.Missing));
    }

    public Task<GuardianLinkDetails> CreateAsync(Guid mosqueId, CreateGuardian input,
        IPAddress? ip, CancellationToken ct) => InTransactionAsync(async () =>
        {
            var scope = await access.LockActorAsync(ct);
            if (!input.RelationshipConfirmed) throw new GuardianException(GuardianError.InvalidInput);
            await access.LockStudentAsync(scope, mosqueId, input.StudentId, true, ct);
            if (await guardians.CurrentLinkAsync(input.StudentId, ct) is not null)
                throw new GuardianException(GuardianError.Conflict);
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(), UserName = input.UserName, IsActive = true,
                PhoneNumber = AccountPhone.Normalize(input.PhoneNumber, required: true), CreatedAt = Now
            };
            var guardian = new Guardian
            {
                Id = Guid.NewGuid(), UserId = user.Id, FullName = Name(input.FullName), CreatedAt = Now
            };
            Ensure(await users.CreateAsync(user, input.Password));
            Ensure(await users.AssignRoleAsync(user, "Guardian"));
            guardians.Add(guardian);
            var link = new StudentGuardianLink
            {
                Id = Guid.NewGuid(), StudentId = input.StudentId, GuardianId = guardian.Id,
                LinkedAt = Now, LinkedByUserId = scope.UserId
            };
            guardians.AddLink(link);
            Append(scope.UserId, mosqueId, guardian.Id, AuditAction.GuardianCreated, ip, null,
                new Dictionary<string, object?>
                {
                    ["userId"] = user.Id, ["userName"] = user.UserName, ["fullName"] = guardian.FullName,
                    ["phoneNumber"] = user.PhoneNumber, ["studentId"] = link.StudentId,
                    ["linkId"] = link.Id, ["linkedAt"] = link.LinkedAt
                });
            await work.SaveChangesAsync(ct);
            var account = await guardians.GetByUserAsync(user.Id, ct) ?? throw new GuardianException(GuardianError.Missing);
            return new GuardianLinkDetails(link.Id, link.StudentId, link.LinkedAt, GuardianMapping.Details(account));
        }, ct);

    public Task<GuardianDetails> PatchAsync(Guid mosqueId, Guid guardianId, string? version,
        IReadOnlyDictionary<string, string?> changes, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var scope = await access.LockActorAsync(ct);
            var visible = await guardians.GetAsync(scope, mosqueId, guardianId, ct)
                ?? throw new GuardianException(GuardianError.Missing);
            var user = await users.LockUserAsync(visible.UserId, ct) ?? throw new GuardianException(GuardianError.Missing);
            await access.LockMosqueAsync(scope, mosqueId, ct);
            if (await guardians.GetAsync(scope, mosqueId, guardianId, ct) is null ||
                await users.RoleAsync(user.Id, ct) != "Guardian") throw new GuardianException(GuardianError.Missing);
            var guardian = await guardians.LockAsync(guardianId, ct) ?? throw new GuardianException(GuardianError.Missing);
            if (!string.Equals(version, user.ConcurrencyStamp, StringComparison.Ordinal))
                throw new GuardianException(GuardianError.Conflict);
            if (!scope.IsSuperAdmin && changes.Count > 0 &&
                await guardians.ManagedAccountMosqueAsync(scope.UserId, user.Id, ct) != mosqueId)
                throw new AccountException(AccountError.Forbidden);

            var before = new Dictionary<string, object?>();
            var after = new Dictionary<string, object?>();
            foreach (var (field, value) in changes)
            {
                string? oldValue = field switch
                {
                    "fullName" => guardian.FullName,
                    "userName" => user.UserName,
                    "phoneNumber" => user.PhoneNumber,
                    _ => throw new GuardianException(GuardianError.InvalidInput)
                };
                string? newValue = field switch
                {
                    "fullName" => Name(value),
                    "phoneNumber" => AccountPhone.Normalize(value, required: true),
                    _ => value
                };
                if (oldValue == newValue) continue;
                before[field] = oldValue;
                after[field] = newValue;
                if (field == "fullName") guardian.FullName = newValue!;
                else if (field == "userName") user.UserName = newValue;
                else user.PhoneNumber = newValue;
            }
            if (after.Count > 0)
            {
                guardian.UpdatedAt = user.UpdatedAt = Now;
                Ensure(await users.UpdateAsync(user));
                if (after.ContainsKey("userName"))
                    await sessions.RevokeAsync(user.Id, null, null, "UserNameChanged", Now, ct);
                Append(scope.UserId, mosqueId, guardianId, AuditAction.GuardianUpdated, ip, before, after);
                await work.SaveChangesAsync(ct);
            }
            return GuardianMapping.Details(await guardians.GetByUserAsync(user.Id, ct)
                ?? throw new GuardianException(GuardianError.Missing));
        }, ct);

    private void RequireGuardian()
    {
        if (current.Session.Role != "Guardian") throw new AccountException(AccountError.Forbidden);
    }

    private static string Name(string? value)
    {
        var name = value?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 200) throw new GuardianException(GuardianError.InvalidInput);
        return name;
    }

    private async Task<T> InTransactionAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        try { return await work.ExecuteAsync(operation, ct); }
        catch (ConcurrencyConflictException) { throw new GuardianException(GuardianError.Conflict); }
        catch (ConstraintConflictException) { throw new GuardianException(GuardianError.Conflict); }
    }

    private void Append(Guid actor, Guid mosqueId, Guid guardianId, AuditAction action, IPAddress? ip,
        Dictionary<string, object?>? before, Dictionary<string, object?> after) =>
        audit.Append(new AuditLog
        {
            UserId = actor, MosqueId = mosqueId, EntityType = "Guardian", EntityId = guardianId.ToString(),
            Action = action, OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = JsonSerializer.Serialize(after), CreatedAt = Now, IpAddress = ip
        });
}
