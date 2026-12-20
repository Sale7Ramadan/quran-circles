using System.Net;
using System.Text.Json;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Education;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Education;

public sealed class EducationAccess(IAccountRepository users, ISessionRepository sessions, ICurrentUser current,
    IEducationContextRepository contexts, IUnitOfWork work, IAuditRepository audit, TimeProvider clock,
    QuranPageRangeValidator pages)
{
    public const int MaxTextLength = 10000;
    public DateTime Now => EducationTime.Microseconds(clock.GetUtcNow().UtcDateTime);

    public EducationReader Reader(params string[] roles)
    {
        var actor = current.Session;
        if (!roles.Contains(actor.Role)) throw new AccountException(AccountError.Forbidden);
        return new(actor.UserId, actor.Role);
    }

    public async Task<EducationReader> LockActorAsync(CancellationToken ct)
    {
        await users.LockAssignmentsAsync(ct);
        var actor = current.Session;
        await users.LockUserAsync(actor.UserId, ct);
        var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        if (live.Role is not ("SuperAdmin" or "MosqueAdmin" or "Teacher"))
            throw new AccountException(AccountError.Forbidden);
        return new(live.UserId, live.Role);
    }

    public async Task LockContextAsync(EducationReader actor, EducationContextData context, CancellationToken ct)
    {
        foreach (var id in new[] { context.StudentUserId, context.TeacherUserId }.Distinct().Order())
            if (id != actor.UserId) await users.LockUserAsync(id, ct);
        await contexts.LockAsync(context.MosqueId, context.StudentId, context.CircleId, ct);
    }

    public static bool IsClosed(EducationContextData c) => IsClosed(c.EnrollmentEndedAt, c.AssignmentEndedAt,
        c.MembershipEndedAt, c.TeacherMembershipEndedAt);

    public static bool IsClosed(DateTime? enrollmentEndedAt, DateTime? assignmentEndedAt,
        DateTime? membershipEndedAt, DateTime? teacherMembershipEndedAt) =>
        enrollmentEndedAt != null || assignmentEndedAt != null || membershipEndedAt != null || teacherMembershipEndedAt != null;

    public static void Writer(EducationReader actor, EducationContextData c, string label)
    {
        if (actor.Role == "Teacher" && actor.UserId != c.TeacherUserId)
            throw new AccountException(AccountError.Forbidden);
        if (IsClosed(c)) throw new EducationException(EducationError.Conflict, $"سجل {label} مغلق ولا يمكن تعديله أو حذفه.");
        if (!c.IsMosqueActive || !c.IsCircleActive || !c.IsStudentActive || !c.IsTeacherActive ||
            !c.IsStudentRole || !c.IsTeacherRole || c.MembershipStatus != 1)
            throw new EducationException(EducationError.Conflict, "الكتابة تتطلب جامعاً وحلقة وحسابي الطالب والمعلم وعضوياتهما فعالين.");
    }

    public void Validate(short juzNumber, short fromPage, short toPage, DateTime occurredAt, EducationContextData c, DateTime now, string label)
    {
        if (!pages.TryCountPages(juzNumber, fromPage, toPage, out _) ||
            occurredAt > now || occurredAt < c.EnrolledAt || occurredAt < c.AssignedAt ||
            occurredAt < c.StudentJoinedAt || occurredAt < c.TeacherJoinedAt)
            throw new EducationException(EducationError.InvalidInput, $"نطاق الصفحات أو وقت {label} خارج الحدود المسموحة.");
    }

    public static string? Text(string? value)
    {
        if (value?.Length > MaxTextLength) throw new EducationException(EducationError.InvalidInput);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public static EducationFilter Filter(int page, int size, Guid? enrollmentId, string? from, string? to)
    {
        if (page < 1 || size is < 1 or > 100 || (long)(page - 1) * size > int.MaxValue || enrollmentId == Guid.Empty)
            throw new EducationException(EducationError.InvalidInput);
        DateTime? first = null, last = null;
        if (from != null)
        {
            if (!EducationTime.TryParseInstant(from, out var value)) throw new EducationException(EducationError.InvalidInput);
            first = value;
        }
        if (to != null)
        {
            if (!EducationTime.TryParseInstant(to, out var value)) throw new EducationException(EducationError.InvalidInput);
            last = value;
        }
        if (first.HasValue && last.HasValue && first >= last) throw new EducationException(EducationError.InvalidInput);
        return new(page, size, enrollmentId, first, last);
    }

    public void Append(Guid actor, Guid mosqueId, Guid recordId, string entityType, AuditAction action,
        object? before, object? after, IPAddress? ip) => audit.Append(new AuditLog
        {
            UserId = actor, MosqueId = mosqueId, EntityType = entityType, EntityId = recordId.ToString(),
            Action = action, OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = after == null ? null : JsonSerializer.Serialize(after), CreatedAt = Now, IpAddress = ip
        });

    public async Task<T> TransactionAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        try { return await work.ExecuteAsync(operation, ct); }
        catch (ConcurrencyConflictException) { throw new EducationException(EducationError.Conflict); }
        catch (ConstraintConflictException) { throw new EducationException(EducationError.Conflict); }
    }
}
