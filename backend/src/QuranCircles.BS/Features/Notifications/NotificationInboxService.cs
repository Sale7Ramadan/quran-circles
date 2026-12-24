using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Auth;
using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Notifications;
using QuranCircles.Data.Features.Notifications.Models;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Notifications;

public sealed class NotificationInboxService(INotificationInboxRepository inbox, ISessionRepository sessions,
    ICurrentUser current, IUnitOfWork work, TimeProvider clock)
{
    public async Task<NotificationInboxResponse> ListAsync(int page, int pageSize, string? type, Guid? studentId,
        bool? read, string? from, string? to, CancellationToken ct)
    {
        var userId = await GuardianAsync(ct);
        var filter = Filter(page, pageSize, type, studentId, read, from, to);
        var result = await inbox.ListAsync(userId, Now, filter, ct);
        int pages = (int)Math.Ceiling(result.TotalCount / (double)pageSize);
        return new(result.Items.Select(Map).ToArray(), page, pageSize, result.TotalCount, pages, page < pages, page > 1);
    }

    public async Task<NotificationUnreadCount> UnreadCountAsync(CancellationToken ct) =>
        new(await inbox.UnreadCountAsync(await GuardianAsync(ct), Now, ct));

    public async Task<NotificationInboxItem> GetAsync(Guid id, CancellationToken ct)
    {
        if (id == Guid.Empty) throw new NotificationInboxException(NotificationInboxError.InvalidInput);
        return Map(await inbox.GetAsync(await GuardianAsync(ct), id, Now, ct)
            ?? throw new NotificationInboxException(NotificationInboxError.Missing));
    }

    public Task<NotificationInboxItem> MarkReadAsync(Guid id, CancellationToken ct) => work.ExecuteAsync(async () =>
    {
        if (id == Guid.Empty) throw new NotificationInboxException(NotificationInboxError.InvalidInput);
        var userId = await GuardianAsync(ct);
        var notification = await inbox.LockAsync(userId, id, Now, ct)
            ?? throw new NotificationInboxException(NotificationInboxError.Missing);
        if (notification.ReadAt == null) notification.ReadAt = Now;
        await work.SaveChangesAsync(ct);
        return Map(notification);
    }, ct);

    public Task MarkAllReadAsync(CancellationToken ct) => work.ExecuteAsync(async () =>
    {
        await inbox.MarkAllReadAsync(await GuardianAsync(ct), Now, ct);
        return true;
    }, ct);

    private async Task<Guid> GuardianAsync(CancellationToken ct)
    {
        var actor = current.Session;
        var live = await sessions.LiveAsync(actor.UserId, actor.SessionId, Now, ct)
            ?? throw new AccountException(AccountError.Unauthorized);
        if (live.Role != "Guardian") throw new AccountException(AccountError.Forbidden);
        return live.UserId;
    }

    private static NotificationInboxFilter Filter(int page, int size, string? type, Guid? studentId,
        bool? read, string? from, string? to)
    {
        if (page < 1 || size is < 1 or > 100 || (long)(page - 1) * size > int.MaxValue || studentId == Guid.Empty)
            throw new NotificationInboxException(NotificationInboxError.InvalidInput);
        NotificationType? parsed = null;
        if (type != null)
        {
            if (!NotificationTypeNames.TryParse(type, out var value))
                throw new NotificationInboxException(NotificationInboxError.InvalidInput);
            parsed = value;
        }
        DateTime? first = null, last = null;
        if (from != null)
        {
            if (!EducationTime.TryParseInstant(from, out var value)) throw new NotificationInboxException(NotificationInboxError.InvalidInput);
            first = value;
        }
        if (to != null)
        {
            if (!EducationTime.TryParseInstant(to, out var value)) throw new NotificationInboxException(NotificationInboxError.InvalidInput);
            last = value;
        }
        if (first.HasValue && last.HasValue && first >= last) throw new NotificationInboxException(NotificationInboxError.InvalidInput);
        return new(page, size, parsed, studentId, read, first, last);
    }

    private static NotificationInboxItem Map(Notification notification) => new(notification.Id,
        NotificationTypeNames.Format(notification.Type), notification.Title, notification.Body,
        notification.StudentId, notification.MosqueId, notification.EntityId, notification.CreatedAt, notification.ReadAt);

    private DateTime Now => EducationTime.Microseconds(clock.GetUtcNow().UtcDateTime);
}
