using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Enrollments;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class EndEnrollmentRequest
{
    public required Guid EnrollmentId { get; init; }
}
