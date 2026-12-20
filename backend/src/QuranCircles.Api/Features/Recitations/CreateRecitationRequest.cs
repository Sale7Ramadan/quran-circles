using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using QuranCircles.BS.Features.Recitations;

namespace QuranCircles.Api.Features.Recitations;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateRecitationRequest
{
    [Range(1, 30)] public short JuzNumber { get; init; }
    [Range(1, 604)] public short FromPage { get; init; }
    [Range(1, 604)] public short ToPage { get; init; }
    [JsonConverter(typeof(OffsetInstantConverter))] public DateTimeOffset? RecitationAt { get; init; }
    [MaxLength(RecitationAccess.MaxTextLength)] public string? MemorizationText { get; init; }
    [MaxLength(RecitationAccess.MaxTextLength)] public string? RecitationText { get; init; }
    [MaxLength(RecitationAccess.MaxTextLength)] public string? Notes { get; init; }
}
