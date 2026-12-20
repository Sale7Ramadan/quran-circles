using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Homeworks;

namespace QuranCircles.Api.Features.Homeworks;

[ApiController, Authorize(Roles = "Guardian"), Route("api/v1/guardian/children/{studentId:guid}/homeworks")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GuardianHomeworksController(HomeworkReadService reads) : ControllerBase
{
    [HttpGet]
    public Task<HomeworkListResponse> List(Guid studentId, [FromQuery] EducationPageQuery query, CancellationToken ct) =>
        reads.ChildListAsync(studentId, query.Page, query.PageSize, query.EnrollmentId, query.FromDate, query.ToDate, ct);
    [HttpGet("{id:guid}")]
    public Task<HomeworkDetails> Get(Guid studentId, Guid id, CancellationToken ct) => reads.ChildGetAsync(studentId, id, ct);
}
