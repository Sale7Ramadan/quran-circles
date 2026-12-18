using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Students;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class StudentMembershipRequest
{
    public required Guid MembershipId { get; init; }
}
