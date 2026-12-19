using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.CircleLevels;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PatchCircleLevelRequest
{
    private readonly Dictionary<string, object?> changes = [];
    [Range(typeof(uint), "1", "4294967295")]
    public uint Version { get; init; }
    [MaxLength(100)]
    public string? Name
    {
        get => changes.GetValueOrDefault("name") as string;
        init => changes["name"] = value;
    }
    public string? Description
    {
        get => changes.GetValueOrDefault("description") as string;
        init => changes["description"] = value;
    }
    [Range(0, int.MaxValue)]
    public int? DisplayOrder
    {
        get => changes.GetValueOrDefault("displayOrder") as int?;
        init => changes["displayOrder"] = value;
    }
    [JsonIgnore]
    public IReadOnlyDictionary<string, object?> Changes => changes;
}
