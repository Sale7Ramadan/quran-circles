using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.MosqueAdmins;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class AssignMosqueAdminRequest
{
    public required Guid UserId { get; init; }
}
