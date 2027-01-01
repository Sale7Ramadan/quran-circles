using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.MosqueAdmins;

namespace QuranCircles.Api.Features.MosqueAdmins;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin")]
[Route("api/v1/mosques/{mosqueId:guid}/admins")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MosqueAdminAssignmentsController(MosqueAdminAssignmentService assignments) : ControllerBase
{
    [HttpGet]
    public Task<MosqueAdminAssignmentListResponse> List(Guid mosqueId, [FromQuery] AssignmentListQuery query,
        CancellationToken ct) => assignments.ListAsync(mosqueId, query.Page, query.PageSize, ct);

    [HttpPost, Authorize(Roles = Roles.SuperAdmin)]
    [ProducesResponseType<MosqueAdminAssignmentDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<MosqueAdminAssignmentDetails>> Assign(Guid mosqueId,
        AssignMosqueAdminRequest request, CancellationToken ct)
    {
        var created = await assignments.AssignAsync(mosqueId, request.UserId,
            HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(List), new { mosqueId }, created);
    }

    [HttpDelete("{assignmentId:guid}"), Authorize(Roles = Roles.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> End(Guid mosqueId, Guid assignmentId, CancellationToken ct)
    {
        await assignments.EndAsync(mosqueId, assignmentId, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }
}
