using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Enrollments;

namespace QuranCircles.Api.Features.Enrollments;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin")]
[Route("api/v1/mosques/{mosqueId:guid}/teachers/{teacherId:guid}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TeacherCirclesController(TeacherCircleReadService reads) : ControllerBase
{
    [HttpGet("circles")]
    public Task<TeacherCircleListResponse> Current(Guid mosqueId, Guid teacherId,
        [FromQuery] EnrollmentPageQuery query, CancellationToken ct) =>
        reads.AdminCirclesAsync(mosqueId, teacherId, false, query.Page, query.PageSize, ct);

    [HttpGet("history")]
    public Task<TeacherCircleListResponse> History(Guid mosqueId, Guid teacherId,
        [FromQuery] EnrollmentPageQuery query, CancellationToken ct) =>
        reads.AdminCirclesAsync(mosqueId, teacherId, true, query.Page, query.PageSize, ct);
}
