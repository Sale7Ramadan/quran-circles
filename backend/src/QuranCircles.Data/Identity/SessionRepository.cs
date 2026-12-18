using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Identity;

public sealed record LiveSession(Guid UserId, string UserName, string Role, Guid SessionId, SessionPlatform Platform);

public interface ISessionRepository
{
    Task<LiveSession?> LiveAsync(Guid userId, Guid sessionId, DateTime now, CancellationToken ct);
    Task<Guid?> OwnerAsync(string hash, CancellationToken ct);
    Task<RefreshToken?> TokenForUpdateAsync(string hash, CancellationToken ct);
    Task<UserSession?> SessionForUpdateAsync(Guid userId, Guid sessionId, CancellationToken ct);
    Task<List<UserSession>> ListAsync(Guid userId, DateTime now, CancellationToken ct);
    void AddSession(UserSession session);
    void AddToken(RefreshToken token);
    Task<int> RevokeAsync(Guid userId, Guid? only, Guid? except, string reason, DateTime now, CancellationToken ct);
    Task RemoveExpiredHashesAsync(Guid userId, DateTime now, CancellationToken ct);
}

internal sealed class SessionRepository(QuranCirclesDbContext db) : ISessionRepository
{
    private IQueryable<UserSession> Live(Guid userId, DateTime now) =>
        db.UserSessions.Where(s => s.UserId == userId && s.RevokedAt == null &&
            s.ExpiresAt > now && s.LastUsedAt > now.AddDays(-30));

    public Task<LiveSession?> LiveAsync(Guid userId, Guid sessionId, DateTime now, CancellationToken ct) =>
        (from session in Live(userId, now)
         join user in db.Users on session.UserId equals user.Id
         join link in db.UserRoles on user.Id equals link.UserId
         join role in db.Roles on link.RoleId equals role.Id
         where session.Id == sessionId && user.IsActive
         select new LiveSession(user.Id, user.UserName!, role.Name!, session.Id, session.Platform))
        .SingleOrDefaultAsync(ct);

    public Task<Guid?> OwnerAsync(string hash, CancellationToken ct) =>
        (from token in db.RefreshTokens
         join session in db.UserSessions on token.SessionId equals session.Id
         where token.TokenHash == hash
         select (Guid?)session.UserId).SingleOrDefaultAsync(ct);

    // Mutations lock the account first, then load fresh session and token state.
    public async Task<RefreshToken?> TokenForUpdateAsync(string hash, CancellationToken ct) =>
        (await db.RefreshTokens.FromSql($"""
            SELECT * FROM "RefreshTokens" WHERE "TokenHash" = {hash} FOR UPDATE
            """).ToListAsync(ct)).SingleOrDefault();

    public async Task<UserSession?> SessionForUpdateAsync(Guid userId, Guid sessionId, CancellationToken ct) =>
        (await db.UserSessions.FromSql($"""
            SELECT * FROM "UserSessions" WHERE "Id" = {sessionId} AND "UserId" = {userId} FOR UPDATE
            """).ToListAsync(ct)).SingleOrDefault();

    public Task<List<UserSession>> ListAsync(Guid userId, DateTime now, CancellationToken ct) =>
        Live(userId, now).AsNoTracking().OrderByDescending(s => s.LastUsedAt).ThenBy(s => s.Id).ToListAsync(ct);

    public void AddSession(UserSession session) => db.UserSessions.Add(session);
    public void AddToken(RefreshToken token) => db.RefreshTokens.Add(token);

    public async Task<int> RevokeAsync(Guid userId, Guid? only, Guid? except, string reason,
        DateTime now, CancellationToken ct)
    {
        var target = db.UserSessions.Where(s => s.UserId == userId);
        if (only.HasValue) target = target.Where(s => s.Id == only.Value);
        if (except.HasValue) target = target.Where(s => s.Id != except.Value);

        var count = await target.Where(s => s.RevokedAt == null).ExecuteUpdateAsync(set => set
            .SetProperty(s => s.RevokedAt, now).SetProperty(s => s.RevocationReason, reason), ct);

        await db.RefreshTokens.Where(t => t.RevokedAt == null && target.Any(s => s.Id == t.SessionId))
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.RevokedAt, now), ct);

        return count;
    }

    public Task RemoveExpiredHashesAsync(Guid userId, DateTime now, CancellationToken ct) =>
        db.RefreshTokens.Where(t => db.UserSessions.Any(s =>
            s.Id == t.SessionId && s.UserId == userId && s.ExpiresAt <= now)).ExecuteDeleteAsync(ct);
}
