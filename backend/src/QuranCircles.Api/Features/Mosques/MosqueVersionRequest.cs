using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Mosques;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class MosqueVersionRequest
{
    [Range(typeof(uint), "1", "4294967295")]
    public uint Version { get; init; }
}
