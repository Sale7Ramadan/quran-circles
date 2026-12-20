using System.Net;
using System.Text.Json;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.BS.Features.Enrollments;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.BS.Features.Students;

public sealed class StudentMembershipService(IStudentRepository students, IAccountRepository users,
    IMosqueRepository mosques, ISessionRepository sessions, IAuditRepository audit,
    IUnitOfWork work, ICurrentUser current, TimeProvider clock, EnrollmentLifecycle enrollmentLifecycle)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public Task EndAsync(Guid mosqueId, Guid studentId, Guid membershipId, IPAddress? ip, CancellationToken ct) =>
        InTransactionAsync(async () =>
        {
            var scope = await LockActorAsync(ct);
            var membership = await LockMembershipAsync(scope, mosqueId, studentId, membershipId, ct);
            if (membership.EndedAt != null) return false;
            var endedAt = Now;
            if (endedAt < membership.JoinedAt) throw new StudentException(StudentError.Conflict);
            await enrollmentLifecycle.EndForMembershipAsync(mosqueId, studentId, membershipId,
                scope.UserId, endedAt, ip, ct);
            students.EndMembership(membership, endedAt);
            Append(scope.UserId, membership, AuditAction.StudentMembershipEnded, ip,
                new Dictionary<string, object?> { ["status"] = 1, ["endedAt"] = null },
                new Dictionary<string, object?> { ["status"] = 2, ["endedAt"] = endedAt });
            return true;
        }, ct);

    public Task<StudentDetails> ReactivateAsync(Guid mosqueId, Guid studentId, Guid membershipId,
        IPAddress? ip, CancellationToken ct) => InTransactionAsync(async () =>
        {
            var scope = await LockActorAsync(ct);
            var previous = await LockMembershipAsync(scope, mosqueId, studentId, membershipId, ct);
            if (previous.EndedAt == null || await students.HasActiveMembershipAsync(studentId, ct) ||
                await students.LatestMembershipIdAsync(studentId, ct) != membershipId)
                throw new StudentException(StudentError.Conflict);
            var visible = await students.GetAsync(scope, mosqueId, studentId, ct)
                ?? throw new StudentException(StudentError.Missing);
            if (!visible.Account.IsActive) throw new StudentException(StudentError.Conflict);
            var joinedAt = Now;
            if (previous.EndedAt > joinedAt) throw new StudentException(StudentError.Conflict);
            var membership = new StudentMosqueMembership
            {
                Id = Guid.NewGuid(), StudentId = studentId, MosqueId = mosqueId,
                Status = StudentMembershipStatus.Active, JoinedAt = joinedAt, CreatedByUserId = scope.UserId
            };
            students.AddMembership(membership);
            Append(scope.UserId, membership, AuditAction.StudentRejoined, ip, null,
                new Dictionary<string, object?>
                {
                    ["previousMembershipId"] = membershipId, ["status"] = 1, ["joinedAt"] = membership.JoinedAt
                });
            await work.SaveChangesAsync(ct);
            return StudentMapping.Details(await students.GetAsync(scope, mosqueId, studentId, ct)
                ?? throw new StudentException(StudentError.Missing));
        }, ct);

    private async Task<StudentMosqueMembership> LockMembershipAsync(MosqueScope scope, Guid mosqueId,
        Guid studentId, Guid membershipId, CancellationToken ct)
    {
        if (membershipId == Guid.Empty) throw new StudentException(StudentError.InvalidInput);
        var candidate = await students.GetMembershipAsync(scope, mosqueId, studentId, membershipId, ct)
            ?? throw new StudentException(StudentError.Missing);
        await users.LockUserAsync(candidate.UserId, ct);
        if (await mosques.LockAsync(scope, mosqueId, ct) is null) throw new StudentException(StudentError.Missing);
        var row = await students.GetMembershipAsync(scope, mosqueId, studentId, membershipId, ct)
            ?? throw new StudentException(StudentError.Missing);
        return row.Membership;
    }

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
        catch (ConcurrencyConflictException) { throw new StudentException(StudentError.Conflict); }
        catch (ConstraintConflictException) { throw new StudentException(StudentError.Conflict); }
    }

    private void Append(Guid actor, StudentMosqueMembership membership, AuditAction action, IPAddress? ip,
        Dictionary<string, object?>? before, Dictionary<string, object?> after) =>
        audit.Append(new AuditLog
        {
            UserId = actor, MosqueId = membership.MosqueId, EntityType = "StudentMosqueMembership",
            EntityId = membership.Id.ToString(), Action = action,
            OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = JsonSerializer.Serialize(after), CreatedAt = Now, IpAddress = ip
        });
}
