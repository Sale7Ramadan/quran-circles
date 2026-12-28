using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Library.Requests;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PatchSectionRequest : LibraryVersionRequest
{
    private readonly Dictionary<string, object?> changes = [];

    public string? Title
    {
        get => changes.GetValueOrDefault("title") as string;
        init => changes["title"] = value;
    }
    public string? Body
    {
        get => changes.GetValueOrDefault("body") as string;
        init => changes["body"] = value;
    }
    public int? DisplayOrder
    {
        get => changes.GetValueOrDefault("displayOrder") as int?;
        init => changes["displayOrder"] = value;
    }

    [JsonIgnore]
    public IReadOnlyDictionary<string, object?> Changes => changes;
}
