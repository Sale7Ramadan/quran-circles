using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Features.Mosques.Models;
using QuranCircles.Data.Features.Students.Models;

namespace QuranCircles.BS.Features.Guardians;

// Shared authorization and lock order for account creation and link operations.
public sealed class GuardianAccess(IAccountRepository users, IMosqueRepository mosques,
    IStudentRepository students, ISessionRepository sessions, ICurrentUser current, TimeProvider clock)
{
    public MosqueScope Scope() => ToScope(current.Session.UserId, current.Session.Role);

    public async Task<MosqueScope> LockActorAsync(CancellationToken ct)
    {
        await users.LockAssignmentsAsync(ct);
        var actor = current.Session;
        await users.LockUserAsync(actor.UserId, ct);
        var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, clock.GetUtcNow().UtcDateTime, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        return ToScope(live.UserId, live.Role);
    }

    public async Task LockMosqueAsync(MosqueScope scope, Guid mosqueId, CancellationToken ct)
    {
        if (await mosques.LockAsync(scope, mosqueId, ct) is null) throw new GuardianException(GuardianError.Missing);
    }

    public async Task CheckMosqueAsync(MosqueScope scope, Guid mosqueId, CancellationToken ct)
    {
        if (await mosques.GetAsync(scope, mosqueId, ct) is null) throw new GuardianException(GuardianError.Missing);
    }

    public async Task<StudentEntry> StudentAsync(MosqueScope scope, Guid mosqueId, Guid studentId,
        bool active, CancellationToken ct)
    {
        var student = await students.GetAsync(scope, mosqueId, studentId, ct)
            ?? throw new GuardianException(GuardianError.Missing);
        if (active && student.Status != StudentMembershipStatus.Active) throw new GuardianException(GuardianError.Missing);
        return student;
    }

    public async Task<StudentEntry> LockStudentAsync(MosqueScope scope, Guid mosqueId, Guid studentId,
        bool active, CancellationToken ct)
    {
        var student = await StudentAsync(scope, mosqueId, studentId, active, ct);
        await users.LockUserAsync(student.Account.UserId, ct);
        await LockMosqueAsync(scope, mosqueId, ct);
        if (await students.LockAsync(studentId, ct) is null) throw new GuardianException(GuardianError.Missing);
        return await StudentAsync(scope, mosqueId, studentId, active, ct);
    }

    public static void Page(int page, int pageSize)
    {
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue)
            throw new GuardianException(GuardianError.InvalidInput);
    }

    private static MosqueScope ToScope(Guid userId, string role)
    {
        if (role is not (Roles.SuperAdmin or "MosqueAdmin")) throw new AccountException(AccountError.Forbidden);
        return new(userId, role == Roles.SuperAdmin);
    }
}
