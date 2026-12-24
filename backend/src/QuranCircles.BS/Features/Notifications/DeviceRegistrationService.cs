using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Notifications;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Notifications;

public sealed class DeviceRegistrationService(IUserDeviceRepository devices, ISessionRepository sessions,
    ICurrentUser current, AuthService auth, IUnitOfWork work, TimeProvider clock)
{
    public Task RegisterAsync(string? fid, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(fid)) throw new DeviceRegistrationException(DeviceRegistrationError.InvalidInput);
        return ExecuteAsync(() => RegisterCoreAsync(fid, ct), ct);
    }

    public Task UnregisterAsync(CancellationToken ct) => ExecuteAsync(() => UnregisterCoreAsync(ct), ct);

    private async Task<bool> RegisterCoreAsync(string fid, CancellationToken ct)
    {
        var actor = await GuardianAsync(ct);
        var fidOwner = await devices.FindActiveByFidAsync(fid, ct);
        var userIds = new[] { actor.UserId, fidOwner?.UserId ?? actor.UserId }.Distinct().OrderBy(id => id).ToArray();
        await devices.LockUsersAsync(userIds, ct);
        actor = await GuardianAsync(ct);
        fidOwner = await devices.FindActiveByFidAsync(fid, ct);
        if (fidOwner != null && !userIds.Contains(fidOwner.UserId))
            throw new ConstraintConflictException();
        var sessionIds = new[] { actor.SessionId, fidOwner?.SessionId ?? actor.SessionId }.Distinct().OrderBy(id => id).ToArray();
        await devices.LockSessionsAsync(sessionIds, ct);
        actor = await GuardianAsync(ct);
        if (await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct) is null)
            throw new AccountException(AccountError.Unauthorized);

        var conflicts = await devices.LockActiveConflictsAsync(actor.SessionId, fid, ct);
        var currentDevice = conflicts.SingleOrDefault(d => d.SessionId == actor.SessionId && d.UserId == actor.UserId);
        if (currentDevice is { IsActive: true } && currentDevice.FirebaseInstallationId == fid)
        {
            currentDevice.LastSeenAt = Now < currentDevice.CreatedAt ? currentDevice.CreatedAt : Now;
            return true;
        }

        if (conflicts.Count > 0)
        {
            foreach (var device in conflicts)
            {
                device.IsActive = false;
                device.FirebaseInstallationId = null;
            }
            await devices.CancelIncompleteAsync(conflicts.Select(d => d.Id).ToArray(), Now, "DeviceReplaced", ct);
            await work.SaveChangesAsync(ct);
        }

        var now = Now;
        devices.Add(new UserDevice
        {
            Id = Guid.NewGuid(), UserId = actor.UserId, SessionId = actor.SessionId,
            FirebaseInstallationId = fid, DeviceName = await devices.SessionDeviceNameAsync(actor.UserId, actor.SessionId, ct),
            IsActive = true, CreatedAt = now, LastSeenAt = now
        });
        return true;
    }

    private async Task<bool> UnregisterCoreAsync(CancellationToken ct)
    {
        var actor = await GuardianAsync(ct);
        await devices.LockUsersAsync([actor.UserId], ct);
        actor = await GuardianAsync(ct);
        await devices.LockSessionsAsync([actor.SessionId], ct);
        actor = await GuardianAsync(ct);
        await devices.DisableForSessionsAsync(actor.UserId, actor.SessionId, null, Now, ct, "DeviceUnregistered");
        return true;
    }

    private async Task<bool> ExecuteAsync(Func<Task<bool>> operation, CancellationToken ct)
    {
        try
        {
            return await work.ExecuteAsync(operation, ct);
        }
        catch (ConstraintConflictException)
        {
            try
            {
                return await work.ExecuteAsync(operation, ct);
            }
            catch (ConstraintConflictException)
            {
                throw new DeviceRegistrationException(DeviceRegistrationError.Conflict);
            }
        }
    }

    private async Task<CurrentSession> GuardianAsync(CancellationToken ct)
    {
        var actor = current.Session;
        var live = await auth.AuthenticateAsync(actor.UserId, actor.SessionId, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        if (live.Role != "Guardian") throw new AccountException(AccountError.Forbidden);
        return live;
    }

    private DateTime Now => EducationTime.Microseconds(clock.GetUtcNow().UtcDateTime);
}
