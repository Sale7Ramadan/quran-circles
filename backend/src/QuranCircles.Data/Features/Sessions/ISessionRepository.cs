using QuranCircles.Data.Features.Sessions.Models;

namespace QuranCircles.Data.Features.Sessions;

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
