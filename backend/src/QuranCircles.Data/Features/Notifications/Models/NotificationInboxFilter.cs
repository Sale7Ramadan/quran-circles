namespace QuranCircles.Data.Features.Notifications.Models;

public sealed record NotificationInboxFilter(int Page, int PageSize, NotificationType? Type, Guid? StudentId,
    bool? Read, DateTime? FromDate, DateTime? ToDate);
