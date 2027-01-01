using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Education;

namespace QuranCircles.Api.Features.Revisions;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PatchRevisionRequest
{
    private readonly Dictionary<string, object?> changes = [];
    [Range(typeof(uint), "1", "4294967295")] public required uint Version { get; init; }
    [Range(1, 30)] public short? JuzNumber { get => changes.GetValueOrDefault("juzNumber") as short?; init => changes["juzNumber"] = value; }
    [Range(1, 604)] public short? FromPage { get => changes.GetValueOrDefault("fromPage") as short?; init => changes["fromPage"] = value; }
    [Range(1, 604)] public short? ToPage { get => changes.GetValueOrDefault("toPage") as short?; init => changes["toPage"] = value; }
    [JsonConverter(typeof(OffsetInstantConverter))]
    public DateTimeOffset? RevisionAt { get => changes.GetValueOrDefault("revisionAt") as DateTimeOffset?; init => changes["revisionAt"] = value; }
    [Range(1, 4)]
    public short? Rating { get => changes.GetValueOrDefault("rating") as short?; init => changes["rating"] = value; }
    [MaxLength(EducationAccess.MaxTextLength)]
    public string? RevisionText { get => changes.GetValueOrDefault("revisionText") as string; init => changes["revisionText"] = value; }
    [MaxLength(EducationAccess.MaxTextLength)]
    public string? Notes { get => changes.GetValueOrDefault("notes") as string; init => changes["notes"] = value; }
    [JsonIgnore] public IReadOnlyDictionary<string, object?> Changes => changes;
}
