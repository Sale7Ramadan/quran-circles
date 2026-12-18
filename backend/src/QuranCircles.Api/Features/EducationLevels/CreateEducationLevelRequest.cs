using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.EducationLevels;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateEducationLevelRequest
{
    [Required, MaxLength(100)]
    public string Name { get; init; } = "";
    [Range(0, int.MaxValue)]
    public int DisplayOrder { get; init; }
}
