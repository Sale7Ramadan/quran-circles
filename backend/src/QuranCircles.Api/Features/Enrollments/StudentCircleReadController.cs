using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Enrollments;

namespace QuranCircles.Api.Features.Enrollments;

[ApiController, Authorize(Roles = "Student"), Route("api/v1/student")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentCircleReadController(EnrollmentReadService reads) : ControllerBase
{
    [HttpGet("circle")]
    public Task<StudentCircleResponse> Circle(CancellationToken ct) => reads.OwnCircleAsync(ct);

    [HttpGet("enrollments")]
    public Task<EnrollmentListResponse> History([FromQuery] EnrollmentPageQuery query, CancellationToken ct) =>
        reads.OwnHistoryAsync(query.Page, query.PageSize, ct);
}
