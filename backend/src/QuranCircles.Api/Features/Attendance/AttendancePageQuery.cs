using System.ComponentModel.DataAnnotations;

namespace QuranCircles.Api.Features.Attendance;

public sealed class AttendancePageQuery
{
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 30;
    [MaxLength(10)] public string? FromDate { get; init; }
    [MaxLength(10)] public string? ToDate { get; init; }
    [Range(1, 3)] public short? Status { get; init; }
}
