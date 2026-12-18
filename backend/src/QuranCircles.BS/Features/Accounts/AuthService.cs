using System.Security.Cryptography;
using System.Text;
using QuranCircles.Data.Identity;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Accounts;

public sealed class AuthService(IIdentityRepository users, ISessionRepository sessions,
    IUnitOfWork work, ICurrentUser current, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<CurrentSession?> AuthenticateAsync(Guid userId, Guid sessionId, CancellationToken ct)
    {
        var session = await sessions.LiveAsync(userId, sessionId, Now, ct);
        if (session == null || !Roles.IsKnown(session.Role) ||
            session.Platform is not (SessionPlatform.Android or SessionPlatform.Web)) return null;
        return new CurrentSession(userId, session.UserName, session.Role, sessionId,
            session.Platform == SessionPlatform.Android);
    }

    public async Task<LoginResult> LoginAsync(string name, string password, ClientInfo client, CancellationToken ct)
    {
        var login = await work.ExecuteAsync<LoginResult?>(async () =>
        {
            var user = await users.LockLoginAsync(name, ct);
            if (!await users.CheckLoginAsync(user, password) || user is null) return null;
            if (!Roles.IsKnown(await users.RoleAsync(user.Id, ct))) return null;

            var now = Now;
            await sessions.RemoveExpiredHashesAsync(user.Id, now, ct);
            var session = new UserSession
            {
                Id = Guid.NewGuid(), UserId = user.Id,
                Platform = client.IsAndroid ? SessionPlatform.Android : SessionPlatform.Web,
                DeviceName = client.DeviceName, UserAgent = client.UserAgent, IpAddress = client.Address,
                CreatedAt = now, LastUsedAt = now, ExpiresAt = now.AddDays(90)
            };
            sessions.AddSession(session);
            return Issue(session, now);
        }, ct);

        // Commit Identity's failed-attempt count before returning the generic login error.
        return login ?? throw new AccountException(AccountError.Unauthorized);
    }

    public async Task<LoginResult> RefreshAsync(string value, bool isAndroid, CancellationToken ct)
    {
        var platform = isAndroid ? SessionPlatform.Android : SessionPlatform.Web;
        if (value.Length != 64) throw new AccountException(AccountError.Unauthorized);
        var hash = Hash(value);
        var owner = await sessions.OwnerAsync(hash, ct) ?? throw new AccountException(AccountError.Unauthorized);
        var result = await work.ExecuteAsync<LoginResult?>(async () =>
        {
            var user = await users.LockUserAsync(owner, ct);
            if (user is not { IsActive: true } || !Roles.IsKnown(await users.RoleAsync(owner, ct))) return null;
            var old = await sessions.TokenForUpdateAsync(hash, ct);
            if (old is null) return null;
            var session = await sessions.SessionForUpdateAsync(owner, old.SessionId, ct);
            var now = Now;
            if (session is null || session.Platform != platform || session.RevokedAt != null ||
                session.ExpiresAt <= now || session.LastUsedAt <= now.AddDays(-30)) return null;

            if (old.UsedAt != null)
            {
                await sessions.RevokeAsync(owner, session.Id, null, "RefreshReplay", now, ct);
                return null;
            }
            if (old.RevokedAt != null || old.ExpiresAt <= now) return null;

            session.LastUsedAt = now;
            return Issue(session, now, old);
        }, ct);

        // An exception inside the transaction would roll back replay revocation.
        return result ?? throw new AccountException(AccountError.Unauthorized);
    }

    private LoginResult Issue(UserSession session, DateTime now, RefreshToken? old = null)
    {
        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var expires = now.AddDays(30);
        var token = new RefreshToken
        {
            Id = Guid.NewGuid(), SessionId = session.Id, TokenHash = Hash(secret), CreatedAt = now,
            ExpiresAt = expires < session.ExpiresAt ? expires : session.ExpiresAt
        };
        sessions.AddToken(token);
        if (old != null)
        {
            old.UsedAt = now;
            old.ReplacedByTokenId = token.Id;
        }
        return new LoginResult
        {
            UserId = session.UserId, SessionId = session.Id, RefreshToken = secret, RefreshExpiresAt = token.ExpiresAt
        };
    }

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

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
            if (await AuthenticateAsync(actor.UserId, actor.SessionId, ct) is null)
                throw new AccountException(AccountError.Unauthorized);
            int count = await sessions.RevokeAsync(actor.UserId, only, except, reason, Now, ct);
            if (only != null && count == 0) throw new AccountException(AccountError.Missing);
            return count;
        }, ct);
}
