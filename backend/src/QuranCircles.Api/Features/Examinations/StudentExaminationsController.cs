using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Examinations;

namespace QuranCircles.Api.Features.Examinations;

[ApiController, Authorize(Roles = "Student"), Route("api/v1/student/examinations")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentExaminationsController(ExaminationReadService reads) : ControllerBase
{
    [HttpGet]
    public Task<ExaminationListResponse> List([FromQuery] ExaminationPageQuery query, CancellationToken ct) =>
        reads.OwnListAsync(query.Page, query.PageSize, query.EnrollmentId, query.FromDate, query.ToDate, query.Result, ct);
    [HttpGet("{id:guid}")]
    public Task<ExaminationDetails> Get(Guid id, CancellationToken ct) => reads.OwnGetAsync(id, ct);
}
