using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Revisions;

namespace QuranCircles.Api.Features.Revisions;

[ApiController, Authorize(Roles = "Guardian"), Route("api/v1/guardian/children/{studentId:guid}/revisions")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GuardianRevisionsController(RevisionReadService reads) : ControllerBase
{
    [HttpGet]
    public Task<RevisionListResponse> List(Guid studentId, [FromQuery] EducationPageQuery query, CancellationToken ct) =>
        reads.ChildListAsync(studentId, query.Page, query.PageSize, query.EnrollmentId, query.FromDate, query.ToDate, ct);
    [HttpGet("{id:guid}")]
    public Task<RevisionDetails> Get(Guid studentId, Guid id, CancellationToken ct) => reads.ChildGetAsync(studentId, id, ct);
}
