using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Sessions;

public sealed class SessionService(IAccountRepository users, ISessionRepository sessions,
    IUnitOfWork work, ICurrentUser current, AuthService auth, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<SessionInfo[]> ListAsync(CancellationToken ct)
    {
        var actor = current.Session;
        var list = await sessions.ListAsync(actor.UserId, Now, ct);
        return list.Select(s => new SessionInfo(s.Id, s.Platform.ToString(), s.DeviceName,
            s.CreatedAt, s.LastUsedAt, s.ExpiresAt, s.Id == actor.SessionId)).ToArray();
    }

    public Task LogoutAsync(CancellationToken ct) => RevokeAsync(current.Session.SessionId, null, "Logout", ct);
    public Task LogoutAllAsync(CancellationToken ct) => RevokeAsync(null, null, "LogoutAll", ct);
    public Task LogoutOthersAsync(CancellationToken ct) => RevokeAsync(null, current.Session.SessionId, "LogoutOthers", ct);
    public Task DeleteSessionAsync(Guid sessionId, CancellationToken ct) => RevokeAsync(sessionId, null, "Revoke", ct);

    private Task RevokeAsync(Guid? only, Guid? except, string reason, CancellationToken ct) =>
        work.ExecuteAsync(async () =>
        {
            var actor = current.Session;
            await users.LockUserAsync(actor.UserId, ct);
            if (await auth.AuthenticateAsync(actor.UserId, actor.SessionId, ct) is null)
                throw new AccountException(AccountError.Unauthorized);
            int count = await sessions.RevokeAsync(actor.UserId, only, except, reason, Now, ct);
            if (only != null && count == 0) throw new AccountException(AccountError.Missing);
            return count;
        }, ct);
}
