using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Teachers;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class LinkTeacherRequest
{
    [Required, RegularExpression("[a-zA-Z0-9._-]{3,50}")]
    public string UserName { get; init; } = "";
    public bool RelationshipConfirmed { get; init; }
}
