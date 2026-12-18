using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Mosques;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateMosqueRequest
{
    [Required, MaxLength(200)]
    public string Name { get; init; } = "";
    public string? Description { get; init; }
    [MaxLength(500)]
    public string? Address { get; init; }
    [MaxLength(20)]
    public string? PhoneNumber { get; init; }
    public bool IsActive { get; init; } = true;
}
