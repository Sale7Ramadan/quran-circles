using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.EducationLevels;

namespace QuranCircles.Api.Features.EducationLevels;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin"), Route("api/v1/education-levels")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EducationLevelsController(EducationLevelService levels) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<EducationLevelDetails>> List([FromQuery] bool? isActive, CancellationToken ct) =>
        levels.ListAsync(isActive, ct);

    [HttpGet("permissions")]
    public Task<EducationLevelPermissions> Permissions(CancellationToken ct) => levels.PermissionsAsync(ct);

    [HttpPost]
    [ProducesResponseType<EducationLevelDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<EducationLevelDetails>> Create(CreateEducationLevelRequest request, CancellationToken ct)
    {
        var created = await levels.CreateAsync(request.Name, request.DisplayOrder,
            HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(List), routeValues: null, value: created);
    }

    [HttpPatch("{id:int}")]
    public Task<EducationLevelDetails> Patch(int id, PatchEducationLevelRequest request, CancellationToken ct) =>
        levels.PatchAsync(id, request.Version, request.Changes, HttpContext.Connection.RemoteIpAddress, ct);

    [HttpPost("{id:int}/activate"), Authorize(Roles = Roles.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(int id, EducationLevelVersionRequest request, CancellationToken ct)
    {
        await levels.SetActiveAsync(id, request.Version, true, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/deactivate"), Authorize(Roles = Roles.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(int id, EducationLevelVersionRequest request, CancellationToken ct)
    {
        await levels.SetActiveAsync(id, request.Version, false, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    [HttpDelete("{id:int}"), Authorize(Roles = Roles.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, [FromBody] EducationLevelVersionRequest request, CancellationToken ct)
    {
        await levels.DeleteAsync(id, request.Version, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }
}
