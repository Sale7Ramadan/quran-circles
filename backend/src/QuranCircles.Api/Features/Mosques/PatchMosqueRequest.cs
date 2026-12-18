using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Mosques;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PatchMosqueRequest
{
    private readonly Dictionary<string, string?> changes = [];

    [Range(typeof(uint), "1", "4294967295")]
    public uint Version { get; init; }

    [MaxLength(200)]
    public string? Name
    {
        get => changes.GetValueOrDefault("name");
        init => changes["name"] = value;
    }

    public string? Description
    {
        get => changes.GetValueOrDefault("description");
        init => changes["description"] = value;
    }

    [MaxLength(500)]
    public string? Address
    {
        get => changes.GetValueOrDefault("address");
        init => changes["address"] = value;
    }

    [MaxLength(20)]
    public string? PhoneNumber
    {
        get => changes.GetValueOrDefault("phoneNumber");
        init => changes["phoneNumber"] = value;
    }

    // Omitted fields remain absent. Explicit null clears an optional field.
    [JsonIgnore]
    public IReadOnlyDictionary<string, string?> Changes => changes;
}
