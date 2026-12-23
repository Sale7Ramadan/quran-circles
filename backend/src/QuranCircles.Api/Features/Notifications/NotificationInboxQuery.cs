using System.ComponentModel.DataAnnotations;

namespace QuranCircles.Api.Features.Notifications;

public sealed class NotificationInboxQuery
{
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 30;
    [MaxLength(40)] public string? Type { get; init; }
    public Guid? StudentId { get; init; }
    public bool? Read { get; init; }
    [MaxLength(40)] public string? FromDate { get; init; }
    [MaxLength(40)] public string? ToDate { get; init; }
}
