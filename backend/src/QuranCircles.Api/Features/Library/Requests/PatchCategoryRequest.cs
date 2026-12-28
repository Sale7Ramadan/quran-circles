using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Library.Requests;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PatchCategoryRequest : LibraryVersionRequest
{
    private readonly Dictionary<string, object?> changes = [];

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
    public int? DisplayOrder
    {
        get => changes.GetValueOrDefault("displayOrder") as int?;
        init => changes["displayOrder"] = value;
    }
    public bool? IsActive
    {
        get => changes.GetValueOrDefault("isActive") as bool?;
        init => changes["isActive"] = value;
    }

    [JsonIgnore]
    public IReadOnlyDictionary<string, object?> Changes => changes;
}
