namespace QuranCircles.BS.Features.Notifications;

public sealed record NotificationInboxResponse(IReadOnlyList<NotificationInboxItem> Items, int Page, int PageSize,
    int TotalCount, int TotalPages, bool HasNextPage, bool HasPreviousPage);
