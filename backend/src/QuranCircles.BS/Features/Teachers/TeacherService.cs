using System.Net;
using System.Text.Json;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Features.Teachers;
using QuranCircles.Data.Identity;
using QuranCircles.Data.Persistence;
using static QuranCircles.BS.Features.Accounts.IdentityResultGuard;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.BS.Features.Teachers;

public sealed class TeacherService(ITeacherRepository teachers, IAccountRepository users,
    IMosqueRepository mosques, ISessionRepository sessions, IAuditRepository audit,
    IUnitOfWork work, ICurrentUser current, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<TeacherListResponse> ListAsync(Guid mosqueId, int page, int pageSize,
        string? search, bool? isActive, short? gender, string sortBy, bool descending, CancellationToken ct)
    {
        var scope = Scope(current.Session.UserId, current.Session.Role);
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue ||
            sortBy is not ("fullName" or "createdAt") || (gender.HasValue && gender is not (1 or 2)))
            throw new TeacherException(TeacherError.InvalidInput);
        if (await mosques.GetAsync(scope, mosqueId, ct) is null) throw new TeacherException(TeacherError.Missing);
        var result = await teachers.ListAsync(scope, mosqueId, page, pageSize, search, isActive,
            gender.HasValue ? (TeacherGender)gender.Value : null, sortBy, descending, ct);
        int pages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
        return new TeacherListResponse(result.Items.Select(TeacherMapping.Details).ToArray(),
            page, pageSize, result.TotalCount, pages, page < pages, page > 1);
    }

    public async Task<TeacherDetails> GetAsync(Guid mosqueId, Guid teacherId, CancellationToken ct) =>
        TeacherMapping.Details(await teachers.GetAsync(Scope(current.Session.UserId, current.Session.Role),
            mosqueId, teacherId, ct) ?? throw new TeacherException(TeacherError.Missing));

    public async Task<TeacherProfileDetails> ProfileAsync(CancellationToken ct)
    {
        if (current.Session.Role != "Teacher") throw new AccountException(AccountError.Forbidden);
        return TeacherMapping.Profile(await teachers.GetByUserAsync(current.Session.UserId, ct)
            ?? throw new TeacherException(TeacherError.Missing));
    }

    public Task<TeacherDetails> CreateAsync(Guid mosqueId, CreateTeacher input, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var scope = await LockActorAsync(ct);
            if (await mosques.LockAsync(scope, mosqueId, ct) is null) throw new TeacherException(TeacherError.Missing);
            if (input.Gender is not (1 or 2)) throw new TeacherException(TeacherError.InvalidInput);
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(), UserName = input.UserName, PhoneNumber = AccountPhone.Normalize(input.PhoneNumber),
                IsActive = true, CreatedAt = Now
            };
            var teacher = new Teacher
            {
                Id = Guid.NewGuid(), UserId = user.Id, FullName = Name(input.FullName),
                Gender = (TeacherGender)input.Gender, CreatedAt = Now
            };
            Ensure(await users.CreateAsync(user, input.Password));
            Ensure(await users.AssignRoleAsync(user, "Teacher"));
            teachers.Add(teacher);
            var membership = new TeacherMosqueMembership
            {
                Id = Guid.NewGuid(), TeacherId = teacher.Id, MosqueId = mosqueId,
                JoinedAt = Now, JoinedByUserId = scope.UserId
            };
            teachers.AddMembership(membership);
            Append(scope.UserId, mosqueId, teacher.Id, AuditAction.TeacherCreated, ip, null,
                new Dictionary<string, object?>
                {
                    ["userId"] = user.Id, ["userName"] = user.UserName, ["fullName"] = teacher.FullName,
                    ["gender"] = input.Gender, ["phoneNumber"] = user.PhoneNumber,
                    ["membershipId"] = membership.Id, ["joinedAt"] = membership.JoinedAt
                });
            await work.SaveChangesAsync(ct);
            return TeacherMapping.Details(await teachers.GetAsync(scope, mosqueId, teacher.Id, ct)
                ?? throw new TeacherException(TeacherError.Missing));
        }, ct);

    public Task<TeacherDetails> PatchAsync(Guid mosqueId, Guid teacherId, string? version,
        IReadOnlyDictionary<string, string?> changes, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var scope = await LockActorAsync(ct);
            var visible = await teachers.GetAsync(scope, mosqueId, teacherId, ct)
                ?? throw new TeacherException(TeacherError.Missing);
            var user = await users.LockUserAsync(visible.Account.UserId, ct)
                ?? throw new TeacherException(TeacherError.Missing);
            if (await mosques.LockAsync(scope, mosqueId, ct) is null ||
                await teachers.GetAsync(scope, mosqueId, teacherId, ct) is null ||
                await users.RoleAsync(user.Id, ct) != "Teacher")
                throw new TeacherException(TeacherError.Missing);
            var teacher = await teachers.LockAsync(teacherId, ct) ?? throw new TeacherException(TeacherError.Missing);
            if (!string.Equals(version, user.ConcurrencyStamp, StringComparison.Ordinal))
                throw new TeacherException(TeacherError.Conflict);
            if (!scope.IsSuperAdmin && changes.Count > 0 &&
                await teachers.ManagedAccountMosqueAsync(scope.UserId, user.Id, ct) != mosqueId)
                throw new AccountException(AccountError.Forbidden);

            var before = new Dictionary<string, object?>();
            var after = new Dictionary<string, object?>();
            foreach (var (field, value) in changes)
            {
                string? oldValue = field switch
                {
                    "fullName" => teacher.FullName,
                    "userName" => user.UserName,
                    "phoneNumber" => user.PhoneNumber,
                    _ => throw new TeacherException(TeacherError.InvalidInput)
                };
                string? newValue = field switch
                {
                    "fullName" => Name(value),
                    "phoneNumber" => AccountPhone.Normalize(value),
                    _ => value
                };
                if (oldValue == newValue) continue;
                before[field] = oldValue;
                after[field] = newValue;
                if (field == "fullName") teacher.FullName = newValue!;
                else if (field == "userName") user.UserName = newValue;
                else user.PhoneNumber = newValue;
            }
            if (after.Count > 0)
            {
                teacher.UpdatedAt = user.UpdatedAt = Now;
                // One public account stamp covers both profile and login/phone edits.
                Ensure(await users.UpdateAsync(user));
                if (after.ContainsKey("userName"))
                    await sessions.RevokeAsync(user.Id, null, null, "UserNameChanged", Now, ct);
                Append(scope.UserId, mosqueId, teacherId, AuditAction.TeacherUpdated, ip, before, after);
                await work.SaveChangesAsync(ct);
            }
            return TeacherMapping.Details(await teachers.GetAsync(scope, mosqueId, teacherId, ct)
                ?? throw new TeacherException(TeacherError.Missing));
        }, ct);

    private async Task<MosqueScope> LockActorAsync(CancellationToken ct)
    {
        await users.LockAssignmentsAsync(ct);
        var actor = current.Session;
        await users.LockUserAsync(actor.UserId, ct);
        var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        return Scope(live.UserId, live.Role);
    }

    private static MosqueScope Scope(Guid userId, string role)
    {
        if (role is not (Roles.SuperAdmin or "MosqueAdmin")) throw new AccountException(AccountError.Forbidden);
        return new MosqueScope(userId, role == Roles.SuperAdmin);
    }

    private static string Name(string? value)
    {
        var name = value?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 200)
            throw new TeacherException(TeacherError.InvalidInput, "اسم المعلم مطلوب وحدّه الأقصى 200 حرف.");
        return name;
    }

    private async Task<T> InTransactionAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        try { return await work.ExecuteAsync(operation, ct); }
        catch (ConcurrencyConflictException) { throw new TeacherException(TeacherError.Conflict); }
        catch (ConstraintConflictException) { throw new TeacherException(TeacherError.Conflict); }
    }

    private void Append(Guid actor, Guid mosqueId, Guid teacherId, AuditAction action, IPAddress? ip,
        Dictionary<string, object?>? before, Dictionary<string, object?> after) =>
        audit.Append(new AuditLog
        {
            UserId = actor, MosqueId = mosqueId, EntityType = "Teacher", EntityId = teacherId.ToString(),
            Action = action, OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = JsonSerializer.Serialize(after), CreatedAt = Now, IpAddress = ip
        });
}
