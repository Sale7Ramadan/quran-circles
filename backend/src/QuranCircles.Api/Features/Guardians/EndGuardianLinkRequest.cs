using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Guardians;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class EndGuardianLinkRequest
{
    public required Guid LinkId { get; init; }
}
