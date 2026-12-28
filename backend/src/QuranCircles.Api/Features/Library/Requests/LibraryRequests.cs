using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Library.Requests;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class LibraryVersionRequest
{
    [Range(typeof(uint), "1", "4294967295")]
    public uint Version { get; init; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateCategoryRequest([Required, MaxLength(150)] string Name, string? Description, int DisplayOrder);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateContentRequest(Guid CategoryId, [Required, MaxLength(200)] string Title,
    string? Description, int DisplayOrder);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateSectionRequest([Required, MaxLength(200)] string Title, string? Body,
    int DisplayOrder, uint ContentVersion);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ReorderSectionsRequest(uint ContentVersion, [Required] Guid[] SectionIds);
