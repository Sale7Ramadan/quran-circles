using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Enrollments;

namespace QuranCircles.Api.Features.Enrollments;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin")]
[Route("api/v1/mosques/{mosqueId:guid}/circles/{circleId:guid}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CircleRosterController(EnrollmentReadService reads) : ControllerBase
{
    [HttpGet("students")]
    public Task<EnrollmentRosterResponse> Students(Guid mosqueId, Guid circleId,
        [FromQuery] EnrollmentRosterQuery query, CancellationToken ct) =>
        reads.RosterAsync(mosqueId, circleId, query.Page, query.PageSize, query.Search, ct);

    [HttpGet("summary")]
    public Task<CircleEnrollmentSummary> Summary(Guid mosqueId, Guid circleId, CancellationToken ct) =>
        reads.SummaryAsync(mosqueId, circleId, ct);
}
