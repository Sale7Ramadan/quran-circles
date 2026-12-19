using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Enrollments;

namespace QuranCircles.Api.Features.Enrollments;

[ApiController, Authorize(Roles = "Teacher"), Route("api/v1/teacher")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TeacherCircleReadController(TeacherCircleReadService reads) : ControllerBase
{
    [HttpGet("circles")]
    public Task<TeacherCircleListResponse> Circles([FromQuery] EnrollmentPageQuery query, CancellationToken ct) =>
        reads.OwnCirclesAsync(false, query.Page, query.PageSize, ct);

    [HttpGet("circle-history")]
    public Task<TeacherCircleListResponse> History([FromQuery] EnrollmentPageQuery query, CancellationToken ct) =>
        reads.OwnCirclesAsync(true, query.Page, query.PageSize, ct);

    [HttpGet("schedules")]
    public Task<TeacherScheduleListResponse> Schedules([FromQuery] EnrollmentPageQuery query, CancellationToken ct) =>
        reads.OwnSchedulesAsync(query.Page, query.PageSize, ct);

    [HttpGet("circles/{circleId:guid}/students")]
    public Task<EnrollmentRosterResponse> Students(Guid circleId, [FromQuery] EnrollmentRosterQuery query, CancellationToken ct) =>
        reads.OwnRosterAsync(circleId, query.Page, query.PageSize, query.Search, ct);
}
