using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Recitations;

namespace QuranCircles.Api.Features.Recitations;

[ApiController, Authorize(Roles = "Guardian"), Route("api/v1/guardian/children/{studentId:guid}/recitations")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GuardianRecitationsController(RecitationReadService reads) : ControllerBase
{
    [HttpGet]
    public Task<RecitationListResponse> List(Guid studentId, [FromQuery] EducationPageQuery query, CancellationToken ct) =>
        reads.ChildListAsync(studentId, query.Page, query.PageSize, query.EnrollmentId, query.FromDate, query.ToDate, ct);
    [HttpGet("{id:guid}")]
    public Task<RecitationDetails> Get(Guid studentId, Guid id, CancellationToken ct) => reads.ChildGetAsync(studentId, id, ct);
}
