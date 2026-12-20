using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Revisions;

namespace QuranCircles.Api.Features.Revisions;

[ApiController, Authorize(Roles = "Student"), Route("api/v1/student/revisions")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentRevisionsController(RevisionReadService reads) : ControllerBase
{
    [HttpGet]
    public Task<RevisionListResponse> List([FromQuery] EducationPageQuery query, CancellationToken ct) =>
        reads.OwnListAsync(query.Page, query.PageSize, query.EnrollmentId, query.FromDate, query.ToDate, ct);
    [HttpGet("{id:guid}")]
    public Task<RevisionDetails> Get(Guid id, CancellationToken ct) => reads.OwnGetAsync(id, ct);
}
