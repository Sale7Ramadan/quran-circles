using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Recitations;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class RecitationVersionRequest
{
    [Range(typeof(uint), "1", "4294967295")] public required uint Version { get; init; }
}
