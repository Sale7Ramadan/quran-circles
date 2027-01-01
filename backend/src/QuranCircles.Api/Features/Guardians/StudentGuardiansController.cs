using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QuranCircles.Api.Authentication;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Guardians;

namespace QuranCircles.Api.Features.Guardians;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin")]
[Route("api/v1/mosques/{mosqueId:guid}/students/{studentId:guid}/guardian")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentGuardiansController(GuardianLinkService links) : ControllerBase
{
    [HttpGet]
    public Task<GuardianLinkDetails> Get(Guid mosqueId, Guid studentId, CancellationToken ct) =>
        links.CurrentAsync(mosqueId, studentId, ct);

    [HttpPost, EnableRateLimiting(AccountLimits.GuardianLink)]
    [ProducesResponseType<GuardianLinkDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<GuardianLinkDetails>> Link(Guid mosqueId, Guid studentId,
        LinkGuardianRequest request, CancellationToken ct)
    {
        var linked = await links.LinkAsync(mosqueId, studentId, request.UserName, request.RelationshipConfirmed,
            HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Get), new { mosqueId, studentId }, linked);
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> End(Guid mosqueId, Guid studentId, EndGuardianLinkRequest request, CancellationToken ct)
    {
        await links.EndAsync(mosqueId, studentId, request.LinkId, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }
}
