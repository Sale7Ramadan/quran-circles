using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Examinations;

namespace QuranCircles.Api.Features.Examinations;

[ApiController, Authorize(Roles = "Guardian"), Route("api/v1/guardian/children/{studentId:guid}/examinations")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GuardianExaminationsController(ExaminationReadService reads) : ControllerBase
{
    [HttpGet]
    public Task<ExaminationListResponse> List(Guid studentId, [FromQuery] ExaminationPageQuery query, CancellationToken ct) =>
        reads.ChildListAsync(studentId, query.Page, query.PageSize, query.EnrollmentId, query.FromDate, query.ToDate, query.Result, ct);
    [HttpGet("{examId:guid}")]
    public Task<ExaminationDetails> Get(Guid studentId, Guid examId, CancellationToken ct) => reads.ChildGetAsync(studentId, examId, ct);
}
