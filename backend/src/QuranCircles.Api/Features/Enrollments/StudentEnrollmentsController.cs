using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Enrollments;

namespace QuranCircles.Api.Features.Enrollments;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin")]
[Route("api/v1/mosques/{mosqueId:guid}/students/{studentId:guid}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentEnrollmentsController(EnrollmentService enrollments) : ControllerBase
{
    [HttpGet("enrollments")]
    public Task<EnrollmentListResponse> History(Guid mosqueId, Guid studentId,
        [FromQuery] EnrollmentPageQuery query, CancellationToken ct) =>
        enrollments.HistoryAsync(mosqueId, studentId, query.Page, query.PageSize, ct);

    [HttpGet("enrollments/current")]
    public Task<CurrentEnrollmentResponse> Current(Guid mosqueId, Guid studentId, CancellationToken ct) =>
        enrollments.CurrentAsync(mosqueId, studentId, ct);

    [HttpPost("enrollments")]
    [ProducesResponseType<EnrollmentDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<EnrollmentDetails>> Create(Guid mosqueId, Guid studentId,
        CreateEnrollmentRequest request, CancellationToken ct)
    {
        var created = await enrollments.CreateAsync(mosqueId, studentId, request.CircleId,
            HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Current), new { mosqueId, studentId }, created);
    }

    [HttpDelete("enrollments/current")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> End(Guid mosqueId, Guid studentId,
        EndEnrollmentRequest request, CancellationToken ct)
    {
        await enrollments.EndAsync(mosqueId, studentId, request.EnrollmentId, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    [HttpPost("transfer")]
    public Task<EnrollmentDetails> Transfer(Guid mosqueId, Guid studentId, TransferStudentRequest request, CancellationToken ct) =>
        enrollments.TransferAsync(mosqueId, studentId, request.ExpectedEnrollmentId, request.TargetCircleId,
            request.Reason, HttpContext.Connection.RemoteIpAddress, ct);
}
