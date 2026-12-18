using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.MosqueAdmins;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PatchMosqueAdminRequest
{
    private readonly Dictionary<string, string?> changes = [];

    // Explicit null supports existing Identity rows without a concurrency stamp.
    public required string? Version { get; init; }

    [MaxLength(50)]
    public string? UserName
    {
        get => changes.GetValueOrDefault("userName");
        init => changes["userName"] = value;
    }

    public string? PhoneNumber
    {
        get => changes.GetValueOrDefault("phoneNumber");
        init => changes["phoneNumber"] = value;
    }

    [JsonIgnore]
    public IReadOnlyDictionary<string, string?> Changes => changes;
}
