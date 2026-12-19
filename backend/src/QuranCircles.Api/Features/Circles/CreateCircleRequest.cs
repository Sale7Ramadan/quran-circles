using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Circles;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateCircleRequest
{
    [Required, MaxLength(150)] public string Name { get; init; } = "";
    public string? Description { get; init; }
    [Range(1, 2)] public short Gender { get; init; }
    public Guid? LevelId { get; init; }
    public Guid? TeacherId { get; init; }
    [Required, MaxLength(7)] public List<CircleScheduleRequest> Schedules { get; init; } = [];
}
