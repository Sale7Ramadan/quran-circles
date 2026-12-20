using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Recitations;

namespace QuranCircles.Api.Features.Recitations;

[ApiController, Authorize(Roles = "Student"), Route("api/v1/student/recitations")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentRecitationsController(RecitationReadService reads) : ControllerBase
{
    [HttpGet]
    public Task<RecitationListResponse> List([FromQuery] EducationPageQuery query, CancellationToken ct) =>
        reads.OwnListAsync(query.Page, query.PageSize, query.EnrollmentId, query.FromDate, query.ToDate, ct);
    [HttpGet("{id:guid}")]
    public Task<RecitationDetails> Get(Guid id, CancellationToken ct) => reads.OwnGetAsync(id, ct);
}
