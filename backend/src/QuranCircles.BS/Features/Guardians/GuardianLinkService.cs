using System.Net;
using System.Text.Json;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Guardians;
using QuranCircles.Data.Features.Notifications;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Guardians;

public sealed class GuardianLinkService(IGuardianRepository guardians, IAccountRepository users,
    GuardianAccess access, IAuditRepository audit, IUnitOfWork work, TimeProvider clock, INotificationRepository notifications)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<GuardianLinkDetails> CurrentAsync(Guid mosqueId, Guid studentId, CancellationToken ct)
    {
        var scope = access.Scope();
        await access.StudentAsync(scope, mosqueId, studentId, true, ct);
        var link = await guardians.CurrentLinkAsync(studentId, ct) ?? throw new GuardianException(GuardianError.Missing);
        var guardian = await guardians.GetAsync(scope, mosqueId, link.GuardianId, ct)
            ?? throw new GuardianException(GuardianError.Missing);
        return new(link.Id, studentId, link.LinkedAt, GuardianMapping.Details(guardian));
    }

    public Task<GuardianLinkDetails> LinkAsync(Guid mosqueId, Guid studentId, string userName,
        bool relationshipConfirmed, IPAddress? ip, CancellationToken ct) => InTransactionAsync(async () =>
        {
            var scope = await access.LockActorAsync(ct);
            await access.StudentAsync(scope, mosqueId, studentId, true, ct);
            if (!relationshipConfirmed || string.IsNullOrWhiteSpace(userName) || userName.Length is < 3 or > 50)
                throw new GuardianException(GuardianError.InvalidInput);
            var user = await users.LockLoginAsync(userName, ct);
            if (user == null || !user.IsActive || await users.RoleAsync(user.Id, ct) != "Guardian")
                throw new GuardianException(GuardianError.Missing);
            var guardian = await guardians.GetByUserAsync(user.Id, ct)
                ?? throw new GuardianException(GuardianError.Missing);
            await access.LockStudentAsync(scope, mosqueId, studentId, true, ct);
            if (await guardians.CurrentLinkAsync(studentId, ct) is not null)
                throw new GuardianException(GuardianError.Conflict);
            var linkedAt = Now;
            var link = new StudentGuardianLink
            {
                Id = Guid.NewGuid(), StudentId = studentId, GuardianId = guardian.Id,
                LinkedAt = linkedAt, LinkedByUserId = scope.UserId
            };
            guardians.AddLink(link);
            Append(scope.UserId, mosqueId, link, AuditAction.GuardianLinked, ip, null,
                new Dictionary<string, object?> { ["guardianId"] = guardian.Id, ["linkedAt"] = linkedAt });
            await work.SaveChangesAsync(ct);
            return new GuardianLinkDetails(link.Id, studentId, linkedAt, GuardianMapping.Details(guardian));
        }, ct);

    public Task EndAsync(Guid mosqueId, Guid studentId, Guid linkId, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var scope = await access.LockActorAsync(ct);
            if (linkId == Guid.Empty) throw new GuardianException(GuardianError.InvalidInput);
            await access.StudentAsync(scope, mosqueId, studentId, false, ct);
            var candidate = await guardians.LinkAsync(studentId, linkId, ct)
                ?? throw new GuardianException(GuardianError.Missing);
            var userId = await guardians.UserIdAsync(candidate.GuardianId, ct)
                ?? throw new GuardianException(GuardianError.Missing);
            await users.LockUserAsync(userId, ct);
            await access.LockStudentAsync(scope, mosqueId, studentId, false, ct);
            var link = await guardians.LinkAsync(studentId, linkId, ct)
                ?? throw new GuardianException(GuardianError.Missing);
            if (link.EndedAt != null) return false;
            var endedAt = Now;
            if (endedAt < link.LinkedAt) throw new GuardianException(GuardianError.Conflict);
            guardians.EndLink(link, endedAt);
            await notifications.CancelForLinkAsync(link.Id, endedAt, ct);
            Append(scope.UserId, mosqueId, link, AuditAction.GuardianLinkEnded, ip,
                new Dictionary<string, object?> { ["endedAt"] = null },
                new Dictionary<string, object?> { ["endedAt"] = endedAt });
            return true;
        }, ct);

    private async Task<T> InTransactionAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        try { return await work.ExecuteAsync(operation, ct); }
        catch (ConcurrencyConflictException) { throw new GuardianException(GuardianError.Conflict); }
        catch (ConstraintConflictException) { throw new GuardianException(GuardianError.Conflict); }
    }

    private void Append(Guid actor, Guid mosqueId, StudentGuardianLink link, AuditAction action, IPAddress? ip,
        Dictionary<string, object?>? before, Dictionary<string, object?> after) =>
        audit.Append(new AuditLog
        {
            UserId = actor, MosqueId = mosqueId, EntityType = "StudentGuardianLink", EntityId = link.Id.ToString(),
            Action = action, OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = JsonSerializer.Serialize(after), CreatedAt = Now, IpAddress = ip
        });
}
