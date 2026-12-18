using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Teachers;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateTeacherRequest
{
    [Required, MaxLength(50)]
    public string UserName { get; init; } = "";
    [Required, MaxLength(256)]
    public string Password { get; init; } = "";
    [Required, MaxLength(200)]
    public string FullName { get; init; } = "";
    [Range(1, 2)]
    public short Gender { get; init; }
    [MaxLength(20)]
    public string? PhoneNumber { get; init; }
}
