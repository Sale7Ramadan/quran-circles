using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Circles;

namespace QuranCircles.Api.Features.Circles;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin")]
[Route("api/v1/mosques/{mosqueId:guid}/circles/{circleId:guid}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CircleTeachersController(CircleTeacherService teachers) : ControllerBase
{
    [HttpGet("teacher")]
    public Task<CircleTeacherResponse> Get(Guid mosqueId, Guid circleId, CancellationToken ct) =>
        teachers.GetAsync(mosqueId, circleId, ct);

    [HttpPut("teacher")]
    public Task<CircleTeacherResponse> Replace(Guid mosqueId, Guid circleId, CircleTeacherRequest request, CancellationToken ct) =>
        teachers.ReplaceAsync(mosqueId, circleId, request.Version, request.TeacherId, HttpContext.Connection.RemoteIpAddress, ct);

    [HttpDelete("teacher")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> End(Guid mosqueId, Guid circleId, [FromBody] CircleVersionRequest request, CancellationToken ct)
    {
        await teachers.EndAsync(mosqueId, circleId, request.Version, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    [HttpGet("teacher-history")]
    public Task<CircleTeacherHistoryResponse> History(Guid mosqueId, Guid circleId,
        [FromQuery] CircleTeacherHistoryQuery query, CancellationToken ct) =>
        teachers.HistoryAsync(mosqueId, circleId, query.Page, query.PageSize, ct);
}
