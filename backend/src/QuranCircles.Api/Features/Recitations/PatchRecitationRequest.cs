using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Education;

namespace QuranCircles.Api.Features.Recitations;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PatchRecitationRequest
{
    private readonly Dictionary<string, object?> changes = [];
    [Range(typeof(uint), "1", "4294967295")] public required uint Version { get; init; }
    [Range(1, 30)] public short? JuzNumber { get => changes.GetValueOrDefault("juzNumber") as short?; init => changes["juzNumber"] = value; }
    [Range(1, 604)] public short? FromPage { get => changes.GetValueOrDefault("fromPage") as short?; init => changes["fromPage"] = value; }
    [Range(1, 604)] public short? ToPage { get => changes.GetValueOrDefault("toPage") as short?; init => changes["toPage"] = value; }
    [JsonConverter(typeof(OffsetInstantConverter))]
    public DateTimeOffset? RecitationAt { get => changes.GetValueOrDefault("recitationAt") as DateTimeOffset?; init => changes["recitationAt"] = value; }
    [MaxLength(EducationAccess.MaxTextLength)]
    public string? MemorizationText { get => changes.GetValueOrDefault("memorizationText") as string; init => changes["memorizationText"] = value; }
    [MaxLength(EducationAccess.MaxTextLength)]
    public string? RecitationText { get => changes.GetValueOrDefault("recitationText") as string; init => changes["recitationText"] = value; }
    [MaxLength(EducationAccess.MaxTextLength)]
    public string? Notes { get => changes.GetValueOrDefault("notes") as string; init => changes["notes"] = value; }
    [JsonIgnore] public IReadOnlyDictionary<string, object?> Changes => changes;
}
