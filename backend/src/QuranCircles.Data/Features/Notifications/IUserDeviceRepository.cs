namespace QuranCircles.Data.Features.Notifications;

public interface IUserDeviceRepository
{
    Task DisableForSessionsAsync(Guid userId, Guid? only, Guid? except, DateTime now, CancellationToken ct,
        string lastError = "SessionRevoked");
    Task<UserDevice?> FindActiveBySessionAsync(Guid sessionId, CancellationToken ct);
    Task<UserDevice?> FindActiveByFidAsync(string fid, CancellationToken ct);
    Task LockUsersAsync(Guid[] userIds, CancellationToken ct);
    Task LockSessionsAsync(Guid[] sessionIds, CancellationToken ct);
    Task<List<UserDevice>> LockActiveConflictsAsync(Guid sessionId, string fid, CancellationToken ct);
    Task CancelIncompleteAsync(Guid[] deviceIds, DateTime now, string lastError, CancellationToken ct);
    Task<string?> SessionDeviceNameAsync(Guid userId, Guid sessionId, CancellationToken ct);
    void Add(UserDevice device);
}
