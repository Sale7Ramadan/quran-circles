using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Homeworks;

namespace QuranCircles.Api.Features.Homeworks;

[ApiController, Authorize(Roles = "Student"), Route("api/v1/student/homeworks")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentHomeworksController(HomeworkReadService reads) : ControllerBase
{
    [HttpGet]
    public Task<HomeworkListResponse> List([FromQuery] EducationPageQuery query, CancellationToken ct) =>
        reads.OwnListAsync(query.Page, query.PageSize, query.EnrollmentId, query.FromDate, query.ToDate, ct);
    [HttpGet("{id:guid}")]
    public Task<HomeworkDetails> Get(Guid id, CancellationToken ct) => reads.OwnGetAsync(id, ct);
}
