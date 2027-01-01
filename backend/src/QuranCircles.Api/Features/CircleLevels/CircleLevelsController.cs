using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.CircleLevels;

namespace QuranCircles.Api.Features.CircleLevels;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin")]
[Route("api/v1/mosques/{mosqueId:guid}/circle-levels")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CircleLevelsController(CircleLevelService levels) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<CircleLevelDetails>> List(Guid mosqueId, [FromQuery] bool? isActive, CancellationToken ct) =>
        levels.ListAsync(mosqueId, isActive, ct);

    [HttpGet("{levelId:guid}")]
    public Task<CircleLevelDetails> Get(Guid mosqueId, Guid levelId, CancellationToken ct) =>
        levels.GetAsync(mosqueId, levelId, ct);

    [HttpPost]
    [ProducesResponseType<CircleLevelDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CircleLevelDetails>> Create(Guid mosqueId, CreateCircleLevelRequest request, CancellationToken ct)
    {
        var created = await levels.CreateAsync(mosqueId, request.Name, request.Description, request.DisplayOrder,
            HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Get), new { mosqueId, levelId = created.Id }, created);
    }

    [HttpPatch("{levelId:guid}")]
    public Task<CircleLevelDetails> Patch(Guid mosqueId, Guid levelId, PatchCircleLevelRequest request, CancellationToken ct) =>
        levels.PatchAsync(mosqueId, levelId, request.Version, request.Changes, HttpContext.Connection.RemoteIpAddress, ct);

    [HttpPost("{levelId:guid}/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid mosqueId, Guid levelId, CircleLevelVersionRequest request, CancellationToken ct)
    {
        await levels.SetActiveAsync(mosqueId, levelId, request.Version, true, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    [HttpPost("{levelId:guid}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid mosqueId, Guid levelId, CircleLevelVersionRequest request, CancellationToken ct)
    {
        await levels.SetActiveAsync(mosqueId, levelId, request.Version, false, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    [HttpDelete("{levelId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid mosqueId, Guid levelId, [FromBody] CircleLevelVersionRequest request, CancellationToken ct)
    {
        await levels.DeleteAsync(mosqueId, levelId, request.Version, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }
}
