using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Teachers;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PatchTeacherRequest
{
    private readonly Dictionary<string, string?> changes = [];
    public required string? Version { get; init; }

    [MaxLength(200)]
    public string? FullName
    {
        get => changes.GetValueOrDefault("fullName");
        init => changes["fullName"] = value;
    }

    [MaxLength(50)]
    public string? UserName
    {
        get => changes.GetValueOrDefault("userName");
        init => changes["userName"] = value;
    }

    [MaxLength(20)]
    public string? PhoneNumber
    {
        get => changes.GetValueOrDefault("phoneNumber");
        init => changes["phoneNumber"] = value;
    }

    [JsonIgnore]
    public IReadOnlyDictionary<string, string?> Changes => changes;
}
