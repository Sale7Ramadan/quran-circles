using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Education;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class EducationVersionRequest
{
    [Range(typeof(uint), "1", "4294967295")] public required uint Version { get; init; }
}
