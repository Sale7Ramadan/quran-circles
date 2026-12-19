using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Enrollments;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class TransferStudentRequest
{
    public required Guid ExpectedEnrollmentId { get; init; }
    public required Guid TargetCircleId { get; init; }
    [MaxLength(500)] public string? Reason { get; init; }
}
