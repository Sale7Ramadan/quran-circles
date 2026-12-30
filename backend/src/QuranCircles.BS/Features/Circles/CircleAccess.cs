using System.Net;
using System.Text.Json;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.CircleLevels;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Features.Teachers;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Mosques.Models;
using QuranCircles.Data.Features.Teachers.Models;

namespace QuranCircles.BS.Features.Circles;

// Shared scope, lock order and audit operations for the circle aggregate.
public sealed class CircleAccess(IAccountRepository users, ISessionRepository sessions,
    IMosqueRepository mosques, ICircleRepository circles, ICircleLevelRepository levels,
    ITeacherRepository teachers, IAuditRepository audit, IUnitOfWork work, ICurrentUser current, TimeProvider clock)
{
    public DateTime Now => clock.GetUtcNow().UtcDateTime;
    public MosqueScope Scope() => ToScope(current.Session.UserId, current.Session.Role);

    public async Task<MosqueScope> LockActorAsync(CancellationToken ct)
    {
        await users.LockAssignmentsAsync(ct);
        var actor = current.Session;
        await users.LockUserAsync(actor.UserId, ct);
        var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        return ToScope(live.UserId, live.Role);
    }

    public async Task CheckMosqueAsync(MosqueScope scope, Guid mosqueId, CancellationToken ct)
    {
        if (await mosques.GetAsync(scope, mosqueId, ct) is null) throw new CircleException(CircleError.Missing);
    }

    public async Task LockMosqueAsync(MosqueScope scope, Guid mosqueId, CancellationToken ct)
    {
        if (await mosques.LockAsync(scope, mosqueId, ct) is null) throw new CircleException(CircleError.Missing);
    }

    public async Task<Circle> GetAsync(MosqueScope scope, Guid mosqueId, Guid id, CancellationToken ct) =>
        await circles.GetAsync(scope, mosqueId, id, ct) ?? throw new CircleException(CircleError.Missing);

    public async Task<Circle> LockAsync(MosqueScope scope, Guid mosqueId, Guid id, uint version, CancellationToken ct)
    {
        if (version == 0) throw new CircleException(CircleError.InvalidInput);
        var circle = await circles.LockAsync(scope, mosqueId, id, ct) ?? throw new CircleException(CircleError.Missing);
        if (circle.Version != version) throw new CircleException(CircleError.Conflict);
        return circle;
    }

    public async Task ValidateLevelAsync(MosqueScope scope, Guid mosqueId, Guid? id, CancellationToken ct)
    {
        if (id == null) return;
        if (id == Guid.Empty) throw new CircleException(CircleError.InvalidInput);
        var level = await levels.GetAsync(scope, mosqueId, id.Value, ct) ?? throw new CircleException(CircleError.Missing);
        if (!level.IsActive) throw new CircleException(CircleError.Conflict, "مستوى الحلقة موقوف.");
    }

    // Called before the mosque lock, matching teacher/account administration.
    public async Task<TeacherEntry> LockTeacherAsync(MosqueScope scope, Guid mosqueId, Guid teacherId, CancellationToken ct)
    {
        if (teacherId == Guid.Empty) throw new CircleException(CircleError.InvalidInput);
        var entry = await teachers.GetAsync(scope, mosqueId, teacherId, ct) ?? throw new CircleException(CircleError.Missing);
        await users.LockUserAsync(entry.Account.UserId, ct);
        entry = await teachers.GetAsync(scope, mosqueId, teacherId, ct) ?? throw new CircleException(CircleError.Missing);
        if (!entry.Account.IsActive || entry.JoinedAt > Now)
            throw new CircleException(CircleError.Conflict, "حساب المعلم أو عضويته غير متاح للتعيين.");
        return entry;
    }

    public static void ValidateTeacher(Circle circle, TeacherEntry teacher)
    {
        if ((short)circle.Gender != (short)teacher.Account.Gender)
            throw new CircleException(CircleError.Conflict, "جنس المعلم غير متوافق مع الحلقة.");
    }

    public async Task<TeacherEntry> RefreshTeacherAsync(MosqueScope scope, Guid mosqueId, TeacherEntry expected, CancellationToken ct)
    {
        var fresh = await teachers.GetAsync(scope, mosqueId, expected.Account.Id, ct)
            ?? throw new CircleException(CircleError.Missing);
        if (fresh.MembershipId != expected.MembershipId || !fresh.Account.IsActive || fresh.JoinedAt > Now)
            throw new CircleException(CircleError.Conflict);
        return fresh;
    }

    public void Touch(Circle circle, Guid actor)
    {
        circle.UpdatedAt = Now;
        circle.UpdatedByUserId = actor;
        circles.Touch(circle);
    }

    public void Append(Guid actor, Circle circle, AuditAction action, IPAddress? ip,
        object? before, object? after, Guid? assignmentId = null) =>
        audit.Append(new AuditLog
        {
            UserId = actor, MosqueId = circle.MosqueId,
            EntityType = assignmentId == null ? "Circle" : "CircleTeacherAssignment",
            EntityId = (assignmentId ?? circle.Id).ToString(), Action = action,
            OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = after == null ? null : JsonSerializer.Serialize(after), CreatedAt = Now, IpAddress = ip
        });

    // The caller holds the circle row lock, or owns a new, uncommitted draft.
    internal void StartSuspension(Circle circle, DateTime startedAt)
    {
        circle.IsActive = false;
        circles.AddSuspension(new CircleSuspensionPeriod
        {
            Id = Guid.NewGuid(), CircleId = circle.Id, StartedAt = startedAt
        });
    }

    internal async Task ResumeAsync(Circle circle, Guid actor, IPAddress? ip, CancellationToken ct)
    {
        if (circle.IsActive) return;
        var period = await circles.OpenSuspensionAsync(circle.Id, ct) ?? throw new CircleException(CircleError.Conflict);
        var now = Now;
        if (now < period.StartedAt) throw new CircleException(CircleError.Conflict);
        period.EndedAt = now;
        circle.IsActive = true;
        Touch(circle, actor);
        Append(actor, circle, AuditAction.CircleActivated, ip, new { isActive = false }, new { isActive = true });
    }

    public void Pause(Circle circle, Guid actor, string? reason, IPAddress? ip, DateTime? startedAt = null)
    {
        if (!circle.IsActive) return;
        StartSuspension(circle, startedAt ?? Now);
        Touch(circle, actor);
        Append(actor, circle, AuditAction.CircleDeactivated, ip, new { isActive = true },
            reason == null ? new { isActive = false } : new { isActive = false, reason });
    }

    public static void Page(int page, int pageSize)
    {
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue)
            throw new CircleException(CircleError.InvalidInput);
    }

    public async Task<T> TransactionAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        try { return await work.ExecuteAsync(operation, ct); }
        catch (ConcurrencyConflictException) { throw new CircleException(CircleError.Conflict); }
        catch (ConstraintConflictException) { throw new CircleException(CircleError.Conflict); }
    }

    private static MosqueScope ToScope(Guid userId, string role)
    {
        if (role is not (Roles.SuperAdmin or "MosqueAdmin")) throw new AccountException(AccountError.Forbidden);
        return new(userId, role == Roles.SuperAdmin);
    }
}
