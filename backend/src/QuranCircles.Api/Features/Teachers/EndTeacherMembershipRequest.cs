using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Teachers;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class EndTeacherMembershipRequest
{
    public required Guid MembershipId { get; init; }
}
