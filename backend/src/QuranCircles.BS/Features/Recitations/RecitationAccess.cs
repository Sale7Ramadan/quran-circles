using System.Net;
using System.Text.Json;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Recitations;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Recitations.Models;

namespace QuranCircles.BS.Features.Recitations;

public sealed class RecitationAccess(IAccountRepository users, ISessionRepository sessions, ICurrentUser current,
    IRecitationRepository records, IUnitOfWork work, IAuditRepository audit, TimeProvider clock,
    QuranPageRangeValidator pages)
{
    public const int MaxTextLength = 10000;
    public DateTime Now => EducationTime.Microseconds(clock.GetUtcNow().UtcDateTime);

    public RecitationReader Reader(params string[] roles)
    {
        var actor = current.Session;
        if (!roles.Contains(actor.Role)) throw new AccountException(AccountError.Forbidden);
        return new(actor.UserId, actor.Role);
    }

    public async Task<RecitationReader> LockActorAsync(CancellationToken ct)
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

    public async Task LockContextAsync(RecitationReader actor, RecitationContextData context, CancellationToken ct)
    {
        foreach (var id in new[] { context.StudentUserId, context.TeacherUserId }.Distinct().Order())
            if (id != actor.UserId) await users.LockUserAsync(id, ct);
        await records.LockRootsAsync(context.MosqueId, context.StudentId, context.CircleId, ct);
    }

    public static bool IsClosed(RecitationContextData c) => IsClosed(c.EnrollmentEndedAt, c.AssignmentEndedAt,
        c.MembershipEndedAt, c.TeacherMembershipEndedAt);

    public static bool IsClosed(DateTime? enrollmentEndedAt, DateTime? assignmentEndedAt,
        DateTime? membershipEndedAt, DateTime? teacherMembershipEndedAt) =>
        enrollmentEndedAt != null || assignmentEndedAt != null || membershipEndedAt != null || teacherMembershipEndedAt != null;

    public static void Writer(RecitationReader actor, RecitationContextData c)
    {
        if (actor.Role == "Teacher" && actor.UserId != c.TeacherUserId)
            throw new AccountException(AccountError.Forbidden);
        if (IsClosed(c)) throw new RecitationException(RecitationError.Conflict, "سجل التسميع مغلق ولا يمكن تعديله أو حذفه.");
        if (!c.IsMosqueActive || !c.IsCircleActive || !c.IsStudentActive || !c.IsTeacherActive ||
            !c.IsStudentRole || !c.IsTeacherRole || c.MembershipStatus != 1)
            throw new RecitationException(RecitationError.Conflict, "الكتابة تتطلب جامعاً وحلقة وحسابي الطالب والمعلم وعضوياتهما فعالين.");
    }

    public void Validate(RecitationRecord r, RecitationContextData c, DateTime now)
    {
        if (!pages.TryCountPages(r.JuzNumber, r.FromPage, r.ToPage, out _) ||
            r.RecitationAt > now || r.RecitationAt < c.EnrolledAt || r.RecitationAt < c.AssignedAt ||
            r.RecitationAt < c.StudentJoinedAt || r.RecitationAt < c.TeacherJoinedAt)
            throw new RecitationException(RecitationError.InvalidInput, "نطاق الصفحات أو وقت التسميع خارج الحدود المسموحة.");
    }

    public static string? Text(string? value)
    {
        if (value?.Length > MaxTextLength) throw new RecitationException(RecitationError.InvalidInput);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public static RecitationFilter Filter(int page, int size, Guid? enrollmentId, string? from, string? to)
    {
        if (page < 1 || size is < 1 or > 100 || (long)(page - 1) * size > int.MaxValue || enrollmentId == Guid.Empty)
            throw new RecitationException(RecitationError.InvalidInput);
        DateTime? first = null, last = null;
        if (from != null)
        {
            if (!EducationTime.TryParseInstant(from, out var value)) throw new RecitationException(RecitationError.InvalidInput);
            first = value;
        }
        if (to != null)
        {
            if (!EducationTime.TryParseInstant(to, out var value)) throw new RecitationException(RecitationError.InvalidInput);
            last = value;
        }
        if (first.HasValue && last.HasValue && first >= last) throw new RecitationException(RecitationError.InvalidInput);
        return new(page, size, enrollmentId, first, last);
    }

    public void Append(Guid actor, Guid mosqueId, RecitationRecord record, AuditAction action,
        object? before, object? after, IPAddress? ip) => audit.Append(new AuditLog
        {
            UserId = actor, MosqueId = mosqueId, EntityType = "RecitationRecord", EntityId = record.Id.ToString(),
            Action = action, OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = after == null ? null : JsonSerializer.Serialize(after), CreatedAt = Now, IpAddress = ip
        });

    public async Task<T> TransactionAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        try { return await work.ExecuteAsync(operation, ct); }
        catch (ConcurrencyConflictException) { throw new RecitationException(RecitationError.Conflict); }
        catch (ConstraintConflictException) { throw new RecitationException(RecitationError.Conflict); }
    }
}
