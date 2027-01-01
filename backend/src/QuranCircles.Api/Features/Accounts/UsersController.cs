using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QuranCircles.Api.Authentication;
using QuranCircles.BS.Features.Accounts;

namespace QuranCircles.Api.Features.Accounts;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin"), Route("api/v1/users/{id:guid}")]
public sealed class UsersController(AccountService accounts) : ControllerBase
{
    [HttpPost("reset-password"), EnableRateLimiting(AccountLimits.Reset)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reset(Guid id, ResetPasswordRequest request, CancellationToken ct)
    {
        await accounts.ResetPasswordAsync(id, request.NewPassword, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    [HttpPost("activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        await accounts.SetActiveAsync(id, true, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    [HttpPost("deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        await accounts.SetActiveAsync(id, false, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }
}
