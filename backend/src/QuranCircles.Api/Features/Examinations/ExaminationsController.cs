using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Examinations;

namespace QuranCircles.Api.Features.Examinations;

[ApiController, Authorize(Roles = "SuperAdmin,MosqueAdmin,Teacher")]
[Route("api/v1/mosques/{mosqueId:guid}/students/{studentId:guid}/examinations")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ExaminationsController(ExaminationService records, ExaminationReadService reads) : ControllerBase
{
    [HttpGet]
    public Task<ExaminationListResponse> List(Guid mosqueId, Guid studentId, [FromQuery] ExaminationPageQuery query, CancellationToken ct) =>
        reads.ListAsync(mosqueId, studentId, query.Page, query.PageSize, query.EnrollmentId, query.FromDate, query.ToDate, query.Result, ct);

    [HttpGet("{id:guid}")]
    public Task<ExaminationDetails> Get(Guid mosqueId, Guid studentId, Guid id, CancellationToken ct) => reads.GetAsync(mosqueId, studentId, id, ct);

    [HttpPost]
    [ProducesResponseType<ExaminationDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ExaminationDetails>> Create(Guid mosqueId, Guid studentId, CreateExaminationRequest request, CancellationToken ct)
    {
        var created = await records.CreateAsync(mosqueId, studentId, new(request.Title, request.ExaminationAt, request.Result,
            request.Notes, Questions(request.Questions)), HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Get), new { mosqueId, studentId, id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public Task<ExaminationDetails> Replace(Guid mosqueId, Guid studentId, Guid id, PutExaminationRequest request, CancellationToken ct) =>
        records.ReplaceAsync(mosqueId, studentId, id, request.Version, new(request.Title, request.ExaminationAt!.Value, request.Result,
            request.Notes, Questions(request.Questions)), HttpContext.Connection.RemoteIpAddress, ct);

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid mosqueId, Guid studentId, Guid id, EducationVersionRequest request, CancellationToken ct)
    {
        await records.DeleteAsync(mosqueId, studentId, id, request.Version, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    private static ExaminationQuestionInput[] Questions(List<ExaminationQuestionRequest> questions) =>
        questions.Select(q => new ExaminationQuestionInput(q.QuestionNumber, q.QuestionText, q.MaxScore, q.ObtainedScore, q.Notes)).ToArray();
}
