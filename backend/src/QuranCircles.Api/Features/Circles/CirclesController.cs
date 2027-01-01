using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Circles;

namespace QuranCircles.Api.Features.Circles;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin")]
[Route("api/v1/mosques/{mosqueId:guid}/circles")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CirclesController(CircleService circles) : ControllerBase
{
    [HttpGet]
    public Task<CircleListResponse> List(Guid mosqueId, [FromQuery] CircleListQuery query, CancellationToken ct) =>
        circles.ListAsync(mosqueId, query.Page, query.PageSize, query.Search, query.IsActive,
            query.Gender, query.LevelId, query.TeacherId, query.SortBy, query.SortDirection == "desc", ct);

    [HttpGet("{circleId:guid}")]
    public Task<CircleDetails> Get(Guid mosqueId, Guid circleId, CancellationToken ct) =>
        circles.GetAsync(mosqueId, circleId, ct);

    [HttpPost]
    [ProducesResponseType<CircleDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CircleDetails>> Create(Guid mosqueId, CreateCircleRequest request, CancellationToken ct)
    {
        var created = await circles.CreateAsync(mosqueId, new CreateCircle(request.Name, request.Description,
            request.Gender, request.LevelId, request.TeacherId, request.Schedules.Select(s => s == null ? null! :
                new CircleScheduleInput(s.DayOfWeek, s.StartTime, s.EndTime)).ToArray()),
            HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Get), new { mosqueId, circleId = created.Id }, created);
    }

    [HttpPatch("{circleId:guid}")]
    public Task<CircleDetails> Patch(Guid mosqueId, Guid circleId, PatchCircleRequest request, CancellationToken ct) =>
        circles.PatchAsync(mosqueId, circleId, request.Version, request.Changes, HttpContext.Connection.RemoteIpAddress, ct);

    [HttpPost("{circleId:guid}/activate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid mosqueId, Guid circleId, CircleVersionRequest request, CancellationToken ct)
    {
        await circles.SetActiveAsync(mosqueId, circleId, request.Version, true, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    [HttpPost("{circleId:guid}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid mosqueId, Guid circleId, CircleVersionRequest request, CancellationToken ct)
    {
        await circles.SetActiveAsync(mosqueId, circleId, request.Version, false, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    [HttpDelete("{circleId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid mosqueId, Guid circleId, [FromBody] CircleVersionRequest request, CancellationToken ct)
    {
        await circles.DeleteAsync(mosqueId, circleId, request.Version, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }
}
