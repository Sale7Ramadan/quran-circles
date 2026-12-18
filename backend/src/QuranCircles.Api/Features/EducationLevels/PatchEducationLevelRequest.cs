using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.EducationLevels;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PatchEducationLevelRequest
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

    [Range(0, int.MaxValue)]
    public int? DisplayOrder
    {
        get => changes.GetValueOrDefault("displayOrder") as int?;
        init => changes["displayOrder"] = value;
    }

    // Missing fields retain their values. Explicit null is invalid for both required fields.
    [JsonIgnore]
    public IReadOnlyDictionary<string, object?> Changes => changes;
}
