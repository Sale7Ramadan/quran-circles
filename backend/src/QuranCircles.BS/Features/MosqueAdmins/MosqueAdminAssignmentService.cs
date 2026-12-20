using System.Net;
using System.Text.Json;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.MosqueAdmins;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.BS.Features.MosqueAdmins;

public sealed class MosqueAdminAssignmentService(IMosqueAdminRepository admins, IMosqueRepository mosques,
    IAccountRepository users, ISessionRepository sessions, IUnitOfWork work,
    IAuditRepository audit, ICurrentUser current, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<MosqueAdminAssignmentListResponse> ListAsync(Guid mosqueId,
        int page, int pageSize, CancellationToken ct)
    {
        var actor = current.Session;
        if (actor.Role is not (Roles.SuperAdmin or "MosqueAdmin")) throw new AccountException(AccountError.Forbidden);
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue)
            throw new AccountException(AccountError.InvalidInput);
        var scope = new MosqueScope(actor.UserId, actor.Role == Roles.SuperAdmin);
        if (await mosques.GetAsync(scope, mosqueId, ct) is null) throw new AccountException(AccountError.Missing);
        var result = await admins.ListAssignmentsAsync(scope, mosqueId, page, pageSize, ct);
        int pages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
        var items = result.Items.Select(a => new MosqueAdminAssignmentDetails(
            a.Id, a.UserId, a.UserName, a.IsAccountActive, a.AssignedAt)).ToArray();
        return new MosqueAdminAssignmentListResponse(items, page, pageSize, result.TotalCount,
            pages, page < pages, page > 1);
    }

    public Task<MosqueAdminAssignmentDetails> AssignAsync(Guid mosqueId, Guid userId,
        IPAddress? ip, CancellationToken ct) => work.ExecuteAsync(async () =>
        {
            var actor = await LockActorAsync(ct);
            var user = await users.LockUserAsync(userId, ct) ?? throw new AccountException(AccountError.Missing);
            if (!user.IsActive || await users.RoleAsync(userId, ct) != "MosqueAdmin")
                throw new AccountException(AccountError.Conflict);
            await LockMosqueAsync(mosqueId, actor, ct);
            if (await admins.HasActiveAssignmentAsync(mosqueId, userId, ct))
                throw new AccountException(AccountError.Conflict);

            var assignment = new MosqueAdminAssignment
            {
                Id = Guid.NewGuid(), UserId = userId, MosqueId = mosqueId,
                AssignedByUserId = actor, AssignedAt = Now
            };
            admins.Add(assignment);
            Append(actor, assignment, AuditAction.MosqueAdminAssigned, ip, null,
                new Dictionary<string, object?> { ["userId"] = userId, ["assignedAt"] = assignment.AssignedAt });
            return new MosqueAdminAssignmentDetails(assignment.Id, user.Id, user.UserName!, user.IsActive, assignment.AssignedAt);
        }, ct);

    public Task EndAsync(Guid mosqueId, Guid assignmentId, IPAddress? ip, CancellationToken ct) =>
        work.ExecuteAsync(async () =>
        {
            var actor = await LockActorAsync(ct);
            var candidate = await admins.GetAssignmentAsync(mosqueId, assignmentId, ct)
                ?? throw new AccountException(AccountError.Missing);
            await users.LockUserAsync(candidate.UserId, ct);
            await LockMosqueAsync(mosqueId, actor, ct);
            var assignment = await admins.GetAssignmentAsync(mosqueId, assignmentId, ct)
                ?? throw new AccountException(AccountError.Missing);
            if (assignment.EndedAt != null) return false;

            var endedAt = Now;
            if (endedAt < assignment.AssignedAt) throw new AccountException(AccountError.Conflict);
            admins.End(assignment, endedAt);
            Append(actor, assignment, AuditAction.MosqueAdminAssignmentEnded, ip,
                new Dictionary<string, object?> { ["endedAt"] = null },
                new Dictionary<string, object?> { ["endedAt"] = endedAt });
            return true;
        }, ct);

    private async Task<Guid> LockActorAsync(CancellationToken ct)
    {
        await users.LockAssignmentsAsync(ct);
        var actor = current.Session;
        await users.LockUserAsync(actor.UserId, ct);
        var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        if (live.Role != Roles.SuperAdmin) throw new AccountException(AccountError.Forbidden);
        return live.UserId;
    }

    private async Task LockMosqueAsync(Guid mosqueId, Guid actor, CancellationToken ct)
    {
        if (await mosques.LockAsync(new MosqueScope(actor, true), mosqueId, ct) is null)
            throw new AccountException(AccountError.Missing);
    }

    private void Append(Guid actor, MosqueAdminAssignment assignment, AuditAction action,
        IPAddress? ip, Dictionary<string, object?>? before, Dictionary<string, object?> after) =>
        audit.Append(new AuditLog
        {
            UserId = actor, MosqueId = assignment.MosqueId, EntityType = "MosqueAdminAssignment",
            EntityId = assignment.Id.ToString(), Action = action,
            OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = JsonSerializer.Serialize(after), CreatedAt = Now, IpAddress = ip
        });
}
