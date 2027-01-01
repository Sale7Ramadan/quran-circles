using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Education;

namespace QuranCircles.Api.Features.Revisions;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateRevisionRequest
{
    [Range(1, 30)] public short JuzNumber { get; init; }
    [Range(1, 604)] public short FromPage { get; init; }
    [Range(1, 604)] public short ToPage { get; init; }
    [JsonConverter(typeof(OffsetInstantConverter))] public DateTimeOffset? RevisionAt { get; init; }
    [Range(1, 4)] public short? Rating { get; init; }
    [MaxLength(EducationAccess.MaxTextLength)] public string? RevisionText { get; init; }
    [MaxLength(EducationAccess.MaxTextLength)] public string? Notes { get; init; }
}
