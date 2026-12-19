using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Circles;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PatchCircleRequest
{
    private readonly Dictionary<string, object?> changes = [];
    [Range(typeof(uint), "1", "4294967295")] public uint Version { get; init; }
    [MaxLength(150)]
    public string? Name { get => changes.GetValueOrDefault("name") as string; init => changes["name"] = value; }
    public string? Description { get => changes.GetValueOrDefault("description") as string; init => changes["description"] = value; }
    [Range(1, 2)]
    public short? Gender { get => changes.GetValueOrDefault("gender") as short?; init => changes["gender"] = value; }
    public Guid? LevelId { get => changes.GetValueOrDefault("levelId") as Guid?; init => changes["levelId"] = value; }
    [JsonIgnore] public IReadOnlyDictionary<string, object?> Changes => changes;
}
