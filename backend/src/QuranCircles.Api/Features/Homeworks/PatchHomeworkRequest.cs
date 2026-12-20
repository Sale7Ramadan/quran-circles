using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using QuranCircles.BS.Features.Education;

namespace QuranCircles.Api.Features.Homeworks;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PatchHomeworkRequest
{
    private readonly Dictionary<string, object?> changes = [];
    [Range(typeof(uint), "1", "4294967295")] public required uint Version { get; init; }
    [Range(1, 30)] public short? JuzNumber { get => changes.GetValueOrDefault("juzNumber") as short?; init => changes["juzNumber"] = value; }
    [Range(1, 604)] public short? FromPage { get => changes.GetValueOrDefault("fromPage") as short?; init => changes["fromPage"] = value; }
    [Range(1, 604)] public short? ToPage { get => changes.GetValueOrDefault("toPage") as short?; init => changes["toPage"] = value; }
    [MaxLength(EducationAccess.MaxTextLength)]
    public string? Description { get => changes.GetValueOrDefault("description") as string; init => changes["description"] = value; }
    public DateOnly? DueDate { get => changes.GetValueOrDefault("dueDate") as DateOnly?; init => changes["dueDate"] = value; }
    [JsonIgnore] public IReadOnlyDictionary<string, object?> Changes => changes;
}
