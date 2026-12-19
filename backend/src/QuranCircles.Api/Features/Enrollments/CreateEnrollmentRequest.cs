using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Enrollments;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateEnrollmentRequest
{
    public required Guid CircleId { get; init; }
}
