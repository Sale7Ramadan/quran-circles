using System.ComponentModel.DataAnnotations;

namespace QuranCircles.Api.Features.Circles;

public sealed class CircleTeacherHistoryQuery
{
    [Range(1, int.MaxValue)] public int Page { get; init; } = 1;
    [Range(1, 100)] public int PageSize { get; init; } = 30;
}
