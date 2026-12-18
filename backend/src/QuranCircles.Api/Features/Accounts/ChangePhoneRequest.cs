using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Accounts;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ChangePhoneRequest
{
    public required string? Version { get; init; }
    [MaxLength(20)]
    public required string? PhoneNumber { get; init; }
}
