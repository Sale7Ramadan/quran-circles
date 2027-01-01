using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Guardians;

namespace QuranCircles.Api.Features.Guardians;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin")]
[Route("api/v1/mosques/{mosqueId:guid}/guardians")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GuardiansController(GuardianService guardians) : ControllerBase
{
    [HttpGet]
    public Task<GuardianListResponse> List(Guid mosqueId, [FromQuery] GuardianListQuery query, CancellationToken ct) =>
        guardians.ListAsync(mosqueId, query.Page, query.PageSize, query.Search, query.IsActive,
            query.SortBy, query.SortDirection == "desc", ct);

    [HttpGet("{guardianId:guid}")]
    public Task<GuardianDetails> Get(Guid mosqueId, Guid guardianId, CancellationToken ct) =>
        guardians.GetAsync(mosqueId, guardianId, ct);

    [HttpPost]
    [ProducesResponseType<GuardianLinkDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<GuardianLinkDetails>> Create(Guid mosqueId, CreateGuardianRequest request, CancellationToken ct)
    {
        var created = await guardians.CreateAsync(mosqueId, new CreateGuardian(request.UserName,
            request.Password, request.FullName, request.PhoneNumber, request.StudentId, request.RelationshipConfirmed),
            HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Get), new { mosqueId, guardianId = created.Guardian.Id }, created);
    }

    [HttpPatch("{guardianId:guid}")]
    public Task<GuardianDetails> Patch(Guid mosqueId, Guid guardianId, PatchGuardianRequest request, CancellationToken ct) =>
        guardians.PatchAsync(mosqueId, guardianId, request.Version, request.Changes,
            HttpContext.Connection.RemoteIpAddress, ct);

    [HttpGet("{guardianId:guid}/children")]
    public Task<GuardianChildrenResponse> Children(Guid mosqueId, Guid guardianId,
        [FromQuery] GuardianChildrenQuery query, CancellationToken ct) =>
        guardians.ChildrenAsync(mosqueId, guardianId, query.Page, query.PageSize, ct);
}
