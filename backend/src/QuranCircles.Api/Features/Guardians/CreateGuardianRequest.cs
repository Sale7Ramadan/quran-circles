using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Guardians;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateGuardianRequest
{
    [Required, MaxLength(50)]
    public string UserName { get; init; } = "";
    [Required, MaxLength(256)]
    public string Password { get; init; } = "";
    [Required, MaxLength(200)]
    public string FullName { get; init; } = "";
    [Required, MaxLength(20)]
    public string PhoneNumber { get; init; } = "";
    public required Guid StudentId { get; init; }
    public bool RelationshipConfirmed { get; init; }
}
