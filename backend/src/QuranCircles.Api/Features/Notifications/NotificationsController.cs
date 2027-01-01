using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Notifications;

namespace QuranCircles.Api.Features.Notifications;

[ApiController, Authorize(Roles = "Guardian"), Route("api/v1/notifications")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class NotificationsController(NotificationInboxService inbox) : ControllerBase
{
    [HttpGet]
    public Task<NotificationInboxResponse> List([FromQuery] NotificationInboxQuery query, CancellationToken ct) =>
        inbox.ListAsync(query.Page, query.PageSize, query.Type, query.StudentId, query.Read, query.FromDate, query.ToDate, ct);

    [HttpGet("unread-count")]
    public Task<NotificationUnreadCount> UnreadCount(CancellationToken ct) => inbox.UnreadCountAsync(ct);

    [HttpGet("{id:guid}")]
    public Task<NotificationInboxItem> Get(Guid id, CancellationToken ct) => inbox.GetAsync(id, ct);

    [HttpPatch("{id:guid}/read")]
    public Task<NotificationInboxItem> MarkRead(Guid id, CancellationToken ct) => inbox.MarkReadAsync(id, ct);

    [HttpPatch("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct)
    {
        await inbox.MarkAllReadAsync(ct);
        return NoContent();
    }
}
