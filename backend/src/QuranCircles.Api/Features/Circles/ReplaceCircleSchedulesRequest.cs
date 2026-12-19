using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Circles;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ReplaceCircleSchedulesRequest
{
    [Range(typeof(uint), "1", "4294967295")] public uint Version { get; init; }
    [Required, MaxLength(7)] public required List<CircleScheduleRequest> Schedules { get; init; }
}
