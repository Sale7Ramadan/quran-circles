using System.Net;
using QuranCircles.BS.Features.Files;
using System.Text.Json;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.BS.Features.Mosques;

public sealed class MosqueService(IMosqueRepository mosques, IAccountRepository users,
    ISessionRepository sessions, IAuditRepository audit, IUnitOfWork work,
    ICurrentUser current, TimeProvider clock, ImageService images)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<MosqueListResponse> ListAsync(int page, int pageSize, string? search,
        bool? isActive, string sortBy, bool descending, CancellationToken ct)
    {
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue ||
            sortBy is not ("name" or "createdAt"))
            throw new MosqueException(MosqueError.InvalidInput);

        var actor = current.Session;
        var result = await mosques.ListAsync(Scope(actor.UserId, actor.Role), page, pageSize,
            search?.Trim(), isActive, sortBy, descending, ct);
        var items = result.Items.Select(m => new MosqueSummary(m.Id, m.Name, m.Address,
            m.PhoneNumber, m.IsActive, m.CreatedAt, m.Version)).ToArray();
        int pages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
        return new MosqueListResponse(items, page, pageSize, result.TotalCount, pages,
            page < pages, page > 1);
    }

    public async Task<MosqueDetails> GetAsync(Guid id, CancellationToken ct)
    {
        var actor = current.Session;
        var mosque = await mosques.GetAsync(Scope(actor.UserId, actor.Role), id, ct)
            ?? throw new MosqueException(MosqueError.NotFound);
        return Details(mosque);
    }

    public Task<MosqueDetails> CreateAsync(CreateMosque input, bool isActive, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var scope = await LockScopeAsync(ct);
            RequireSuperAdmin(scope);
            var now = Now;
            var mosque = new Mosque
            {
                Id = Guid.NewGuid(), Name = Name(input.Name), Description = Optional(input.Description),
                Address = Limited(input.Address, 500), PhoneNumber = Limited(input.PhoneNumber, 20),
                IsActive = isActive, CreatedAt = now, CreatedByUserId = scope.UserId
            };
            mosques.Add(mosque);
            Append(scope.UserId, mosque.Id, AuditAction.MosqueCreated, ip, null,
                new Dictionary<string, object?>
                {
                    ["name"] = mosque.Name, ["description"] = mosque.Description,
                    ["address"] = mosque.Address, ["phoneNumber"] = mosque.PhoneNumber,
                    ["isActive"] = mosque.IsActive
                });
            await work.SaveChangesAsync(ct);
            return Details(mosque);
        }, ct);

    public Task<MosqueDetails> PatchAsync(Guid id, uint version,
        IReadOnlyDictionary<string, string?> changes, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var scope = await LockScopeAsync(ct);
            var mosque = await mosques.LockAsync(scope, id, ct) ?? throw new MosqueException(MosqueError.NotFound);
            CheckVersion(mosque, version);
            var before = new Dictionary<string, object?>();
            var after = new Dictionary<string, object?>();
            foreach (var (field, value) in changes)
            {
                string? oldValue = field switch
                {
                    "name" => mosque.Name,
                    "description" => mosque.Description,
                    "address" => mosque.Address,
                    "phoneNumber" => mosque.PhoneNumber,
                    _ => throw new MosqueException(MosqueError.InvalidInput)
                };
                string? newValue = field switch
                {
                    "name" => Name(value),
                    "address" => Limited(value, 500),
                    "phoneNumber" => Limited(value, 20),
                    _ => Optional(value)
                };
                if (oldValue == newValue) continue;
                before[field] = oldValue;
                after[field] = newValue;
                switch (field)
                {
                    case "name": mosque.Name = newValue!; break;
                    case "description": mosque.Description = newValue; break;
                    case "address": mosque.Address = newValue; break;
                    case "phoneNumber": mosque.PhoneNumber = newValue; break;
                }
            }

            if (after.Count > 0)
            {
                mosque.UpdatedAt = Now;
                mosque.UpdatedByUserId = scope.UserId;
                mosques.ExpectVersion(mosque, version);
                Append(scope.UserId, id, AuditAction.MosqueUpdated, ip, before, after);
                await work.SaveChangesAsync(ct);
            }
            return Details(mosque);
        }, ct);

    public Task SetActiveAsync(Guid id, uint version, bool active, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var scope = await LockScopeAsync(ct);
            RequireSuperAdmin(scope);
            var mosque = await mosques.LockAsync(scope, id, ct) ?? throw new MosqueException(MosqueError.NotFound);
            CheckVersion(mosque, version);
            if (mosque.IsActive == active) return false;

            var before = new Dictionary<string, object?> { ["isActive"] = mosque.IsActive };
            mosque.IsActive = active;
            mosque.UpdatedAt = Now;
            mosque.UpdatedByUserId = scope.UserId;
            mosques.ExpectVersion(mosque, version);
            Append(scope.UserId, id, active ? AuditAction.MosqueActivated : AuditAction.MosqueDeactivated,
                ip, before, new Dictionary<string, object?> { ["isActive"] = active });
            return true;
        }, ct);

    public async Task<Stream> OpenLogoAsync(Guid id, CancellationToken ct)
    {
        var actor = current.Session;
        var mosque = await mosques.GetAsync(Scope(actor.UserId, actor.Role), id, ct)
            ?? throw new MosqueException(MosqueError.NotFound);
        return images.OpenRead(ImageService.Logos, mosque.LogoPath);
    }

    public async Task<MosqueDetails> ChangeLogoAsync(Guid id, uint version, UploadedFile? file,
        IPAddress? ip, CancellationToken ct)
    {
        var actor = current.Session;
        var visible = await mosques.GetAsync(Scope(actor.UserId, actor.Role), id, ct)
            ?? throw new MosqueException(MosqueError.NotFound);
        CheckVersion(visible, version);

        return await images.ChangeAsync<MosqueDetails>(ImageService.Logos, file, async key =>
        {
            var scope = await LockScopeAsync(ct);
            var mosque = await mosques.LockAsync(scope, id, ct) ?? throw new MosqueException(MosqueError.NotFound);
            CheckVersion(mosque, version);
            var previous = mosque.LogoPath;
            if (previous == key) return (Details(mosque), null);

            mosque.LogoPath = key;
            mosque.UpdatedByUserId = scope.UserId;
            mosque.UpdatedAt = Now;
            mosques.ExpectVersion(mosque, version);
            Append(scope.UserId, id, AuditAction.MosqueUpdated, ip,
                new() { ["hasLogo"] = previous != null }, new() { ["hasLogo"] = key != null,
                    ["logoAction"] = key == null ? "remove" : previous == null ? "add" : "replace" });
            await work.SaveChangesAsync(ct);
            return (Details(mosque), previous);
        }, mosques.UsesLogoAsync, ct);
    }

    private async Task<MosqueScope> LockScopeAsync(CancellationToken ct)
    {
        var actor = current.Session;
        await users.LockUserAsync(actor.UserId, ct);
        var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        return Scope(live.UserId, live.Role);
    }

    private static MosqueScope Scope(Guid user, string role)
    {
        if (role is not (Roles.SuperAdmin or "MosqueAdmin"))
            throw new AccountException(AccountError.Forbidden);
        return new MosqueScope(user, role == Roles.SuperAdmin);
    }

    private static void RequireSuperAdmin(MosqueScope scope)
    {
        if (!scope.IsSuperAdmin) throw new AccountException(AccountError.Forbidden);
    }

    private static void CheckVersion(Mosque mosque, uint version)
    {
        if (version == 0) throw new MosqueException(MosqueError.InvalidInput);
        if (mosque.Version != version) throw new MosqueException(MosqueError.Conflict);
    }

    private static string Name(string? value)
    {
        var name = value?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 200)
            throw new MosqueException(MosqueError.InvalidInput, "اسم الجامع مطلوب وحدّه الأقصى 200 حرف.");
        return name;
    }

    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Limited(string? value, int maximum)
    {
        var normalized = Optional(value);
        if (normalized?.Length > maximum) throw new MosqueException(MosqueError.InvalidInput);
        return normalized;
    }

    private async Task<T> InTransactionAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        try { return await work.ExecuteAsync(operation, ct); }
        catch (ConcurrencyConflictException) { throw new MosqueException(MosqueError.Conflict); }
    }

    private void Append(Guid actor, Guid id, AuditAction action, IPAddress? ip,
        Dictionary<string, object?>? before, Dictionary<string, object?> after) =>
        audit.Append(new AuditLog
        {
            UserId = actor, MosqueId = id, EntityType = "Mosque", EntityId = id.ToString(),
            Action = action, OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = JsonSerializer.Serialize(after), CreatedAt = Now, IpAddress = ip
        });

    private static MosqueDetails Details(Mosque mosque) => new(mosque.Id, mosque.Name,
        mosque.Description, mosque.Address, mosque.PhoneNumber, mosque.IsActive,
        mosque.CreatedAt, mosque.UpdatedAt, mosque.Version, mosque.LogoPath != null);
}
