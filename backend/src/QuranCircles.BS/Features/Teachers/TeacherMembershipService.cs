using System.Net;
using System.Text.Json;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.BS.Features.Circles;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Features.Teachers;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.BS.Features.Teachers;

public sealed class TeacherMembershipService(ITeacherRepository teachers, IAccountRepository users,
    IMosqueRepository mosques, ISessionRepository sessions, IAuditRepository audit,
    IUnitOfWork work, ICurrentUser current, TimeProvider clock, CircleLifecycle circleLifecycle)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<IReadOnlyList<TeacherMosqueDetails>> MyMosquesAsync(CancellationToken ct)
    {
        if (current.Session.Role != "Teacher") throw new AccountException(AccountError.Forbidden);
        return (await teachers.ListMosquesAsync(current.Session.UserId, ct))
            .Select(m => new TeacherMosqueDetails(m.MembershipId, m.MosqueId, m.MosqueName,
                m.IsMosqueActive, m.JoinedAt, m.EndedAt)).ToArray();
    }

    public Task<TeacherDetails> LinkAsync(Guid mosqueId, string userName, bool relationshipConfirmed,
        IPAddress? ip, CancellationToken ct) => InTransactionAsync(async () =>
        {
            var scope = await LockActorAsync(ct);
            if (await mosques.GetAsync(scope, mosqueId, ct) is null) throw new TeacherException(TeacherError.Missing);
            if (!relationshipConfirmed || string.IsNullOrWhiteSpace(userName) || userName.Length is < 3 or > 50)
                throw new TeacherException(TeacherError.InvalidInput);
            var user = await users.LockLoginAsync(userName, ct);
            if (user == null || !user.IsActive || await users.RoleAsync(user.Id, ct) != "Teacher")
                throw new TeacherException(TeacherError.Missing);
            var account = await teachers.GetByUserAsync(user.Id, ct) ?? throw new TeacherException(TeacherError.Missing);
            if (await mosques.LockAsync(scope, mosqueId, ct) is null) throw new TeacherException(TeacherError.Missing);
            if (await teachers.HasMembershipAsync(mosqueId, account.Id, ct)) throw new TeacherException(TeacherError.Conflict);
            var membership = new TeacherMosqueMembership
            {
                Id = Guid.NewGuid(), TeacherId = account.Id, MosqueId = mosqueId,
                JoinedAt = Now, JoinedByUserId = scope.UserId
            };
            teachers.AddMembership(membership);
            Append(scope.UserId, membership, AuditAction.TeacherLinked, ip, null,
                new Dictionary<string, object?> { ["teacherId"] = account.Id, ["joinedAt"] = membership.JoinedAt });
            await work.SaveChangesAsync(ct);
            return TeacherMapping.Details(await teachers.GetAsync(scope, mosqueId, account.Id, ct)
                ?? throw new TeacherException(TeacherError.Missing));
        }, ct);

    public Task EndAsync(Guid mosqueId, Guid teacherId, Guid membershipId, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var scope = await LockActorAsync(ct);
            if (membershipId == Guid.Empty) throw new TeacherException(TeacherError.InvalidInput);
            var candidate = await teachers.GetMembershipAsync(scope, mosqueId, teacherId, membershipId, ct)
                ?? throw new TeacherException(TeacherError.Missing);
            await users.LockUserAsync(candidate.UserId, ct);
            if (await mosques.LockAsync(scope, mosqueId, ct) is null) throw new TeacherException(TeacherError.Missing);
            var row = await teachers.GetMembershipAsync(scope, mosqueId, teacherId, membershipId, ct)
                ?? throw new TeacherException(TeacherError.Missing);
            var membership = row.Membership;
            if (membership.EndedAt != null) return false;
            var endedAt = Now;
            if (endedAt < membership.JoinedAt) throw new TeacherException(TeacherError.Conflict);
            await circleLifecycle.EndForMembershipAsync(mosqueId, membershipId, scope.UserId, endedAt, ip, ct);
            teachers.EndMembership(membership, scope.UserId, endedAt);
            Append(scope.UserId, membership, AuditAction.TeacherMembershipEnded, ip,
                new Dictionary<string, object?> { ["endedAt"] = null, ["endedByUserId"] = null },
                new Dictionary<string, object?> { ["endedAt"] = endedAt, ["endedByUserId"] = scope.UserId });
            return true;
        }, ct);

    private async Task<MosqueScope> LockActorAsync(CancellationToken ct)
    {
        await users.LockAssignmentsAsync(ct);
        var actor = current.Session;
        await users.LockUserAsync(actor.UserId, ct);
        var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        if (live.Role is not (Roles.SuperAdmin or "MosqueAdmin")) throw new AccountException(AccountError.Forbidden);
        return new MosqueScope(live.UserId, live.Role == Roles.SuperAdmin);
    }

    private async Task<T> InTransactionAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        try { return await work.ExecuteAsync(operation, ct); }
        catch (ConcurrencyConflictException) { throw new TeacherException(TeacherError.Conflict); }
        catch (ConstraintConflictException) { throw new TeacherException(TeacherError.Conflict); }
    }

    private void Append(Guid actor, TeacherMosqueMembership membership, AuditAction action, IPAddress? ip,
        Dictionary<string, object?>? before, Dictionary<string, object?> after) =>
        audit.Append(new AuditLog
        {
            UserId = actor, MosqueId = membership.MosqueId, EntityType = "TeacherMosqueMembership",
            EntityId = membership.Id.ToString(), Action = action,
            OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = JsonSerializer.Serialize(after), CreatedAt = Now, IpAddress = ip
        });
}
