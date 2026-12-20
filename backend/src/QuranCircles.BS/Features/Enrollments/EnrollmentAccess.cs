using System.Net;
using System.Text.Json;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Enrollments;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Enrollments.Models;
using QuranCircles.Data.Features.Mosques.Models;
using QuranCircles.Data.Features.Students.Models;

namespace QuranCircles.BS.Features.Enrollments;

public sealed class EnrollmentAccess(IAccountRepository users, IMosqueRepository mosques,
    IStudentRepository students, IEnrollmentRepository enrollments, ISessionRepository sessions,
    ICurrentUser current, IAuditRepository audit, IUnitOfWork work, TimeProvider clock)
{
    public DateTime Now => clock.GetUtcNow().UtcDateTime;
    public MosqueScope Scope() => ToScope(current.Session.UserId, current.Session.Role);

    public Guid UserId(string role)
    {
        if (current.Session.Role != role) throw new AccountException(AccountError.Forbidden);
        return current.Session.UserId;
    }

    public async Task<MosqueScope> LockActorAsync(CancellationToken ct)
    {
        await users.LockAssignmentsAsync(ct);
        var actor = current.Session;
        await users.LockUserAsync(actor.UserId, ct);
        var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        return ToScope(live.UserId, live.Role);
    }

    public async Task<StudentEntry> LockStudentAsync(MosqueScope scope, Guid mosqueId, Guid studentId, CancellationToken ct)
    {
        var candidate = await students.GetAsync(scope, mosqueId, studentId, ct)
            ?? throw new EnrollmentException(EnrollmentError.Missing);
        await LockStudentRootAsync(scope, mosqueId, studentId, candidate.Account.UserId, ct);
        return await students.GetAsync(scope, mosqueId, studentId, ct)
            ?? throw new EnrollmentException(EnrollmentError.Missing);
    }

    public async Task<EnrollmentEntry> LockRecordAsync(MosqueScope scope, Guid mosqueId, Guid studentId,
        Guid enrollmentId, CancellationToken ct)
    {
        if (enrollmentId == Guid.Empty) throw new EnrollmentException(EnrollmentError.InvalidInput);
        var candidate = await enrollments.GetAsync(scope, mosqueId, studentId, enrollmentId, ct)
            ?? throw new EnrollmentException(EnrollmentError.Missing);
        await LockStudentRootAsync(scope, mosqueId, studentId, candidate.StudentUserId, ct);
        return await enrollments.GetAsync(scope, mosqueId, studentId, enrollmentId, ct)
            ?? throw new EnrollmentException(EnrollmentError.Missing);
    }

    private async Task LockStudentRootAsync(MosqueScope scope, Guid mosqueId, Guid studentId, Guid userId, CancellationToken ct)
    {
        await users.LockUserAsync(userId, ct);
        if (await mosques.LockAsync(scope, mosqueId, ct) is null) throw new EnrollmentException(EnrollmentError.Missing);
        if (await students.LockAsync(studentId, ct) is null) throw new EnrollmentException(EnrollmentError.Missing);
    }

    public void ValidateStudent(StudentEntry student)
    {
        if (student.Status != StudentMembershipStatus.Active || !student.Account.IsActive || student.JoinedAt > Now)
            throw new EnrollmentException(EnrollmentError.Conflict, "التسجيل والنقل يتطلبان حساب طالب وعضوية فعالين.");
    }

    public static void ValidateCircle(StudentEntry student, Circle circle)
    {
        if (!circle.IsActive || (short)student.Account.Gender != (short)circle.Gender)
            throw new EnrollmentException(EnrollmentError.Conflict, "الحلقة موقوفة أو جنسها غير متوافق مع الطالب.");
    }

    public void Append(Guid actor, StudentEnrollment enrollment, AuditAction action, IPAddress? ip,
        object? before, object? after) => audit.Append(new AuditLog
        {
            UserId = actor, MosqueId = enrollment.MosqueId, EntityType = "StudentEnrollment",
            EntityId = enrollment.Id.ToString(), Action = action,
            OldValues = before == null ? null : JsonSerializer.Serialize(before),
            NewValues = after == null ? null : JsonSerializer.Serialize(after), CreatedAt = Now, IpAddress = ip
        });

    public static void Page(int page, int size, string? search = null)
    {
        if (page < 1 || size is < 1 or > 100 || (long)(page - 1) * size > int.MaxValue || search?.Length > 150)
            throw new EnrollmentException(EnrollmentError.InvalidInput);
    }

    public async Task<T> TransactionAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        try { return await work.ExecuteAsync(operation, ct); }
        catch (ConcurrencyConflictException) { throw new EnrollmentException(EnrollmentError.Conflict); }
        catch (ConstraintConflictException) { throw new EnrollmentException(EnrollmentError.Conflict); }
    }

    private static MosqueScope ToScope(Guid userId, string role)
    {
        if (role is not (Roles.SuperAdmin or "MosqueAdmin")) throw new AccountException(AccountError.Forbidden);
        return new(userId, role == Roles.SuperAdmin);
    }
}
