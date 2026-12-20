using System.Net;
using System.Text.Json;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.CircleLevels;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.BS.Features.CircleLevels;

public sealed class CircleLevelService(ICircleLevelRepository levels, IMosqueRepository mosques,
    IAccountRepository users, ISessionRepository sessions, IAuditRepository audit, IUnitOfWork work,
    ICurrentUser current, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<IReadOnlyList<CircleLevelDetails>> ListAsync(Guid mosqueId, bool? isActive, CancellationToken ct)
    {
        var scope = Scope();
        if (await mosques.GetAsync(scope, mosqueId, ct) is null) throw new CircleLevelException(CircleLevelError.NotFound);
        return (await levels.ListAsync(scope, mosqueId, isActive, ct)).Select(Details).ToArray();
    }

    public async Task<CircleLevelDetails> GetAsync(Guid mosqueId, Guid id, CancellationToken ct) =>
        Details(await levels.GetAsync(Scope(), mosqueId, id, ct)
            ?? throw new CircleLevelException(CircleLevelError.NotFound));

    public Task<CircleLevelDetails> CreateAsync(Guid mosqueId, string name, string? description,
        int displayOrder, IPAddress? ip, CancellationToken ct) => InTransactionAsync(async () =>
        {
            var actor = await LockActorAndMosqueAsync(mosqueId, ct);
            var level = new CircleLevel
            {
                Id = Guid.NewGuid(), MosqueId = mosqueId, Name = Name(name), Description = Description(description),
                DisplayOrder = Order(displayOrder), IsActive = true, CreatedAt = Now
            };
            levels.Add(level);
            Append(actor.UserId, level, AuditAction.CircleLevelCreated, ip, null, Values(level));
            await work.SaveChangesAsync(ct);
            return Details(level);
        }, ct);

    public Task<CircleLevelDetails> PatchAsync(Guid mosqueId, Guid id, uint version,
        IReadOnlyDictionary<string, object?> changes, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var actor = await LockActorAndMosqueAsync(mosqueId, ct);
            var level = await LockAsync(actor, mosqueId, id, version, ct);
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
                    case "description":
                        if (value != null && value is not string) throw new CircleLevelException(CircleLevelError.InvalidInput);
                        var description = Description(value as string);
                        if (description == level.Description) break;
                        before[field] = level.Description;
                        after[field] = level.Description = description;
                        break;
                    case "displayOrder":
                        if (value is not int number) throw new CircleLevelException(CircleLevelError.InvalidInput);
                        var order = Order(number);
                        if (order == level.DisplayOrder) break;
                        before[field] = level.DisplayOrder;
                        after[field] = level.DisplayOrder = order;
                        break;
                    default:
                        throw new CircleLevelException(CircleLevelError.InvalidInput);
                }
            }
            if (after.Count > 0)
            {
                level.UpdatedAt = Now;
                Append(actor.UserId, level, AuditAction.CircleLevelUpdated, ip, before, after);
                await work.SaveChangesAsync(ct);
            }
            return Details(level);
        }, ct);

    public Task SetActiveAsync(Guid mosqueId, Guid id, uint version, bool active, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var actor = await LockActorAndMosqueAsync(mosqueId, ct);
            var level = await LockAsync(actor, mosqueId, id, version, ct);
            if (level.IsActive == active) return false;
            var before = new Dictionary<string, object?> { ["isActive"] = level.IsActive };
            level.IsActive = active;
            level.UpdatedAt = Now;
            Append(actor.UserId, level, active ? AuditAction.CircleLevelActivated : AuditAction.CircleLevelDeactivated,
                ip, before, new Dictionary<string, object?> { ["isActive"] = active });
            return true;
        }, ct);

    public Task DeleteAsync(Guid mosqueId, Guid id, uint version, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var actor = await LockActorAndMosqueAsync(mosqueId, ct);
            var level = await LockAsync(actor, mosqueId, id, version, ct);
            levels.Remove(level);
            Append(actor.UserId, level, AuditAction.CircleLevelDeleted, ip, Values(level), null);
            return true;
        }, ct);

    private MosqueScope Scope() => ToScope(current.Session.UserId, current.Session.Role);

    private async Task<MosqueScope> LockActorAndMosqueAsync(Guid mosqueId, CancellationToken ct)
    {
        await users.LockAssignmentsAsync(ct);
        var actor = current.Session;
        await users.LockUserAsync(actor.UserId, ct);
        var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        var scope = ToScope(live.UserId, live.Role);
        if (await mosques.LockAsync(scope, mosqueId, ct) is null) throw new CircleLevelException(CircleLevelError.NotFound);
        return scope;
    }

    private async Task<CircleLevel> LockAsync(MosqueScope scope, Guid mosqueId, Guid id,
        uint version, CancellationToken ct)
    {
        if (version == 0) throw new CircleLevelException(CircleLevelError.InvalidInput);
        var level = await levels.LockAsync(scope, mosqueId, id, ct) ?? throw new CircleLevelException(CircleLevelError.NotFound);
        if (level.Version != version) throw new CircleLevelException(CircleLevelError.Conflict);
        return level;
    }

    private static MosqueScope ToScope(Guid userId, string role)
    {
        if (role is not (Roles.SuperAdmin or "MosqueAdmin")) throw new AccountException(AccountError.Forbidden);
        return new(userId, role == Roles.SuperAdmin);
    }

    private static string Name(string? value)
    {
        var name = value?.Trim();
        return !string.IsNullOrEmpty(name) && name.Length <= 100 ? name :
            throw new CircleLevelException(CircleLevelError.InvalidInput, "اسم المستوى مطلوب وحدّه الأقصى 100 حرف.");
    }

    private static string? Description(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int Order(int value) => value >= 0 ? value :
        throw new CircleLevelException(CircleLevelError.InvalidInput, "ترتيب العرض لا يقبل قيمة سالبة.");

    private async Task<T> InTransactionAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        try { return await work.ExecuteAsync(operation, ct); }
        catch (ConcurrencyConflictException) { throw new CircleLevelException(CircleLevelError.Conflict); }
        catch (ConstraintConflictException)
        {
            throw new CircleLevelException(CircleLevelError.Conflict, "الاسم مستخدم ضمن الجامع أو المستوى مرتبط ببيانات تمنع حذفه.");
        }
    }

    private void Append(Guid actor, CircleLevel level, AuditAction action, IPAddress? ip,
        Dictionary<string, object?>? before, Dictionary<string, object?>? after) =>
        audit.Append(new AuditLog
        {
            UserId = actor, MosqueId = level.MosqueId, EntityType = "CircleLevel", EntityId = level.Id.ToString(),
            Action = action, OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = after == null ? null : JsonSerializer.Serialize(after), CreatedAt = Now, IpAddress = ip
        });

    private static Dictionary<string, object?> Values(CircleLevel level) => new()
    {
        ["name"] = level.Name, ["description"] = level.Description,
        ["displayOrder"] = level.DisplayOrder, ["isActive"] = level.IsActive
    };

    private static CircleLevelDetails Details(CircleLevel level) => new(level.Id, level.MosqueId, level.Name,
        level.Description, level.DisplayOrder, level.IsActive, level.CreatedAt, level.UpdatedAt, level.Version);
}
