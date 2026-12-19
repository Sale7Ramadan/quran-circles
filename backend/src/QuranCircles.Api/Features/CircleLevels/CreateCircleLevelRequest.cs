using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.CircleLevels;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateCircleLevelRequest
{
    [Required, MaxLength(100)]
    public string Name { get; init; } = "";
    public string? Description { get; init; }
    [Range(0, int.MaxValue)]
    public int DisplayOrder { get; init; }
}
