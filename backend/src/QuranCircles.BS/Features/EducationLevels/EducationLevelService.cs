using QuranCircles.BS.Features.Audit;
using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.EducationLevels;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.EducationLevels;

public sealed class EducationLevelService(IEducationLevelRepository levels, IAccountRepository users,
    ISessionRepository sessions, AuditService audit, IUnitOfWork work,
    ICurrentUser current, TimeProvider clock, IMosqueRepository mosques)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<IReadOnlyList<EducationLevelDetails>> ListAsync(bool? isActive, CancellationToken ct)
    {
        if (current.Session.Role is not (Roles.SuperAdmin or "MosqueAdmin"))
            throw new AccountException(AccountError.Forbidden);
        return (await levels.ListAsync(isActive, ct)).Select(Details).ToArray();
    }

    public async Task<EducationLevelPermissions> PermissionsAsync(CancellationToken ct)
    {
        var actor = current.Session;
        var canWrite = actor.Role == Roles.SuperAdmin ||
            (actor.Role == "MosqueAdmin" && await mosques.SoleManagedMosqueAsync(actor.UserId, ct) != null);
        return new(canWrite);
    }

    public Task<EducationLevelDetails> CreateAsync(string name, int displayOrder,
        IPAddress? ip, CancellationToken ct) => InTransactionAsync(async () =>
        {
            var actor = await LockActorAsync(ct, allowMosqueAdmin: true);
            var level = new EducationLevel
            {
                Name = Name(name), DisplayOrder = Order(displayOrder), IsActive = true, CreatedAt = Now
            };
            levels.Add(level);
            // The generated ID is also the audit resource ID.
            await work.SaveChangesAsync(ct);
            Append(actor, level.Id, AuditAction.EducationLevelCreated, ip, null, Values(level));
            return Details(level);
        }, ct);

    public Task<EducationLevelDetails> PatchAsync(int id, uint version,
        IReadOnlyDictionary<string, object?> changes, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var actor = await LockActorAsync(ct, allowMosqueAdmin: true);
            var level = await LockAsync(id, version, ct);
            var before = new Dictionary<string, object?>();
            var after = new Dictionary<string, object?>();
            foreach (var (field, value) in changes)
            {
                switch (field)
                {
                    case "name":
                        var name = Name(value as string);
                        if (name == level.Name) break;
                        before[field] = level.Name;
                        after[field] = level.Name = name;
                        break;
                    case "displayOrder":
                        if (value is not int number) throw new EducationLevelException(EducationLevelError.InvalidInput);
                        var order = Order(number);
                        if (order == level.DisplayOrder) break;
                        before[field] = level.DisplayOrder;
                        after[field] = level.DisplayOrder = order;
                        break;
                    default:
                        throw new EducationLevelException(EducationLevelError.InvalidInput);
                }
            }
            if (after.Count > 0)
            {
                level.UpdatedAt = Now;
                Append(actor, level.Id, AuditAction.EducationLevelUpdated, ip, before, after);
                await work.SaveChangesAsync(ct);
            }
            return Details(level);
        }, ct);

    public Task SetActiveAsync(int id, uint version, bool active, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var actor = await LockActorAsync(ct);
            var level = await LockAsync(id, version, ct);
            if (level.IsActive == active) return false;
            var before = new Dictionary<string, object?> { ["isActive"] = level.IsActive };
            level.IsActive = active;
            level.UpdatedAt = Now;
            Append(actor, level.Id, active ? AuditAction.EducationLevelActivated : AuditAction.EducationLevelDeactivated,
                ip, before, new Dictionary<string, object?> { ["isActive"] = active });
            return true;
        }, ct);

    public Task DeleteAsync(int id, uint version, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var actor = await LockActorAsync(ct);
            var level = await LockAsync(id, version, ct);
            levels.Remove(level);
            Append(actor, level.Id, AuditAction.EducationLevelDeleted, ip, Values(level), null);
            return true;
        }, ct);

    private async Task<(Guid UserId, Guid? MosqueId)> LockActorAsync(
        CancellationToken ct, bool allowMosqueAdmin = false)
    {
        var actor = current.Session;
        await users.LockUserAsync(actor.UserId, ct);
        var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        if (live.Role == Roles.SuperAdmin) return (live.UserId, null);
        if (allowMosqueAdmin && live.Role == "MosqueAdmin")
        {
            await mosques.LockEducationCatalogScopeAsync(ct);
            if (await mosques.SoleManagedMosqueAsync(live.UserId, ct) is { } mosqueId)
                return (live.UserId, mosqueId);
        }

        throw new AccountException(AccountError.Forbidden);
    }

    private async Task<EducationLevel> LockAsync(int id, uint version, CancellationToken ct)
    {
        if (id < 1 || version == 0) throw new EducationLevelException(EducationLevelError.InvalidInput);
        var level = await levels.LockAsync(id, ct) ?? throw new EducationLevelException(EducationLevelError.NotFound);
        if (level.Version != version) throw new EducationLevelException(EducationLevelError.Conflict);
        return level;
    }

    private static string Name(string? value)
    {
        var name = value?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 100)
            throw new EducationLevelException(EducationLevelError.InvalidInput, "اسم التحصيل الدراسي مطلوب وحدّه الأقصى 100 حرف.");
        return name;
    }

    private static int Order(int value) => value >= 0 ? value :
        throw new EducationLevelException(EducationLevelError.InvalidInput, "ترتيب العرض لا يقبل قيمة سالبة.");

    private async Task<T> InTransactionAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        try { return await work.ExecuteAsync(operation, ct); }
        catch (ConcurrencyConflictException) { throw new EducationLevelException(EducationLevelError.Conflict); }
        catch (ConstraintConflictException)
        {
            throw new EducationLevelException(EducationLevelError.Conflict,
                "الاسم مستخدم مسبقاً أو المستوى مرتبط ببيانات تمنع حذفه.");
        }
    }

    private void Append((Guid UserId, Guid? MosqueId) actor, int id, AuditAction action, IPAddress? ip,
        Dictionary<string, object?>? before, Dictionary<string, object?>? after) =>
        audit.Append(actor.UserId, actor.MosqueId, action, "EducationLevel", id.ToString(System.Globalization.CultureInfo.InvariantCulture), ip,
            AuditContract.Changes<LevelAudit>(before), AuditContract.Changes<LevelAudit>(after));

    private static Dictionary<string, object?> Values(EducationLevel level) => new()
    {
        ["name"] = level.Name, ["displayOrder"] = level.DisplayOrder, ["isActive"] = level.IsActive
    };

    private static EducationLevelDetails Details(EducationLevel level) => new(level.Id, level.Name,
        level.DisplayOrder, level.IsActive, level.CreatedAt, level.UpdatedAt, level.Version);
}
