using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Education;

namespace QuranCircles.Api.Features.Recitations;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateRecitationRequest
{
    [Range(1, 30)] public short JuzNumber { get; init; }
    [Range(1, 604)] public short FromPage { get; init; }
    [Range(1, 604)] public short ToPage { get; init; }
    [JsonConverter(typeof(OffsetInstantConverter))] public DateTimeOffset? RecitationAt { get; init; }
    [MaxLength(EducationAccess.MaxTextLength)] public string? MemorizationText { get; init; }
    [MaxLength(EducationAccess.MaxTextLength)] public string? RecitationText { get; init; }
    [MaxLength(EducationAccess.MaxTextLength)] public string? Notes { get; init; }
}
