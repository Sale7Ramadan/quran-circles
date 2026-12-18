using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.MosqueAdmins;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateMosqueAdminRequest
{
    [Required, MaxLength(50)]
    public string UserName { get; init; } = "";
    [Required, MaxLength(256)]
    public string Password { get; init; } = "";
    public string? PhoneNumber { get; init; }
}
