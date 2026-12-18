using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Guardians;

namespace QuranCircles.Api.Features.Guardians;

[ApiController, Authorize(Roles = "Guardian"), Route("api/v1/guardian")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GuardianProfileController(GuardianService guardians) : ControllerBase
{
    [HttpGet("profile")]
    public Task<GuardianDetails> Profile(CancellationToken ct) => guardians.ProfileAsync(ct);

    [HttpGet("children")]
    public Task<GuardianChildrenResponse> Children([FromQuery] GuardianChildrenQuery query, CancellationToken ct) =>
        guardians.MyChildrenAsync(query.Page, query.PageSize, ct);

    [HttpGet("children/{studentId:guid}")]
    public Task<GuardianChildDetails> Child(Guid studentId, CancellationToken ct) => guardians.MyChildAsync(studentId, ct);
}
