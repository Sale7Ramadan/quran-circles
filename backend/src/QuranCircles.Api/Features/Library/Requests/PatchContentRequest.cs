using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Library.Requests;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PatchContentRequest : LibraryVersionRequest
{
    private readonly Dictionary<string, object?> changes = [];

    public Guid? CategoryId
    {
        get => changes.GetValueOrDefault("categoryId") as Guid?;
        init => changes["categoryId"] = value;
    }
    public string? Title
    {
        get => changes.GetValueOrDefault("title") as string;
        init => changes["title"] = value;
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

    [JsonIgnore]
    public IReadOnlyDictionary<string, object?> Changes => changes;
}
