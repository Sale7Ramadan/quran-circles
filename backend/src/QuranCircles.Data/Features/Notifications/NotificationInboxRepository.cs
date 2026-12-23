using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Notifications.Models;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Notifications;

internal sealed class NotificationInboxRepository(QuranCirclesDbContext db) : INotificationInboxRepository
{
    // Visible only to the original recipient while that exact guardian link is still open,
    // and only before CreatedAt UTC plus three calendar months.
    private IQueryable<Notification> Visible(Guid recipientUserId, DateTime now) =>
        from notification in db.Notifications
        join link in db.StudentGuardians on notification.StudentGuardianId equals link.Id
        join guardian in db.Guardians on link.GuardianId equals guardian.Id
        where notification.RecipientUserId == recipientUserId && guardian.UserId == recipientUserId &&
            link.StudentId == notification.StudentId && link.EndedAt == null &&
            notification.CreatedAt.AddMonths(3) > now
        select notification;

    public async Task<NotificationInboxPage> ListAsync(Guid recipientUserId, DateTime now,
        NotificationInboxFilter filter, CancellationToken ct)
    {
        var query = Visible(recipientUserId, now).AsNoTracking();
        if (filter.Type.HasValue) query = query.Where(n => n.Type == filter.Type);
        if (filter.StudentId.HasValue) query = query.Where(n => n.StudentId == filter.StudentId);
        if (filter.Read.HasValue) query = filter.Read.Value ? query.Where(n => n.ReadAt != null) : query.Where(n => n.ReadAt == null);
        if (filter.FromDate.HasValue) query = query.Where(n => n.CreatedAt >= filter.FromDate);
        if (filter.ToDate.HasValue) query = query.Where(n => n.CreatedAt < filter.ToDate);
        int count = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(n => n.CreatedAt).ThenBy(n => n.Id)
            .Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToListAsync(ct);
        return new(rows, count);
    }

    public Task<int> UnreadCountAsync(Guid recipientUserId, DateTime now, CancellationToken ct) =>
        Visible(recipientUserId, now).CountAsync(n => n.ReadAt == null, ct);

    public Task<Notification?> GetAsync(Guid recipientUserId, Guid id, DateTime now, CancellationToken ct) =>
        Visible(recipientUserId, now).AsNoTracking().SingleOrDefaultAsync(n => n.Id == id, ct);

    public async Task<Notification?> LockAsync(Guid recipientUserId, Guid id, DateTime now, CancellationToken ct)
    {
        var locked = (await db.Notifications.FromSql($"""
            SELECT n.* FROM "Notifications" n WHERE n."Id" = {id} AND n."RecipientUserId" = {recipientUserId} FOR UPDATE OF n
            """).ToListAsync(ct)).SingleOrDefault();
        if (locked == null) return null;
        return await Visible(recipientUserId, now).AnyAsync(n => n.Id == id, ct) ? locked : null;
    }

    public Task<int> MarkAllReadAsync(Guid recipientUserId, DateTime now, CancellationToken ct) =>
        Visible(recipientUserId, now).Where(n => n.ReadAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(n => n.ReadAt, now), ct);
}
