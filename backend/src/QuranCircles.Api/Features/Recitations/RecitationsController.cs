using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Recitations;

namespace QuranCircles.Api.Features.Recitations;

[ApiController, Authorize(Roles = "SuperAdmin,MosqueAdmin,Teacher")]
[Route("api/v1/mosques/{mosqueId:guid}/students/{studentId:guid}/recitations")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RecitationsController(RecitationService records, RecitationReadService reads) : ControllerBase
{
    [HttpGet]
    public Task<RecitationListResponse> List(Guid mosqueId, Guid studentId, [FromQuery] EducationPageQuery query, CancellationToken ct) =>
        reads.ListAsync(mosqueId, studentId, query.Page, query.PageSize, query.EnrollmentId, query.FromDate, query.ToDate, ct);

    [HttpGet("{id:guid}")]
    public Task<RecitationDetails> Get(Guid mosqueId, Guid studentId, Guid id, CancellationToken ct) => reads.GetAsync(mosqueId, studentId, id, ct);

    [HttpPost]
    [ProducesResponseType<RecitationDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<RecitationDetails>> Create(Guid mosqueId, Guid studentId, CreateRecitationRequest request, CancellationToken ct)
    {
        var created = await records.CreateAsync(mosqueId, studentId, new(request.JuzNumber, request.FromPage, request.ToPage,
            request.RecitationAt, request.MemorizationText, request.RecitationText, request.Notes), HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Get), new { mosqueId, studentId, id = created.Id }, created);
    }

    [HttpPatch("{id:guid}")]
    public Task<RecitationDetails> Patch(Guid mosqueId, Guid studentId, Guid id, PatchRecitationRequest request, CancellationToken ct) =>
        records.PatchAsync(mosqueId, studentId, id, request.Version, request.Changes, HttpContext.Connection.RemoteIpAddress, ct);

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid mosqueId, Guid studentId, Guid id, EducationVersionRequest request, CancellationToken ct)
    {
        await records.DeleteAsync(mosqueId, studentId, id, request.Version, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }
}
