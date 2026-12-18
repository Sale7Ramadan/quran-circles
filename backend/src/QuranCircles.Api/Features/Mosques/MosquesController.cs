using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Mosques;

namespace QuranCircles.Api.Features.Mosques;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin"), Route("api/v1/mosques")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MosquesController(MosqueService mosques) : ControllerBase
{
    [HttpGet]
    public Task<MosqueListResponse> List([FromQuery] MosqueListQuery query, CancellationToken ct) =>
        mosques.ListAsync(query.Page, query.PageSize, query.Search, query.IsActive,
            query.SortBy, query.SortDirection == "desc", ct);

    [HttpGet("{mosqueId:guid}")]
    public Task<MosqueDetails> Get(Guid mosqueId, CancellationToken ct) => mosques.GetAsync(mosqueId, ct);

    [HttpPost, Authorize(Roles = Roles.SuperAdmin)]
    public async Task<ActionResult<MosqueDetails>> Create(CreateMosqueRequest request, CancellationToken ct)
    {
        var created = await mosques.CreateAsync(new CreateMosque(request.Name, request.Description,
            request.Address, request.PhoneNumber), request.IsActive, HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Get), new { mosqueId = created.Id }, created);
    }

    [HttpPatch("{mosqueId:guid}")]
    public Task<MosqueDetails> Patch(Guid mosqueId, PatchMosqueRequest request, CancellationToken ct) =>
        mosques.PatchAsync(mosqueId, request.Version, request.Changes, HttpContext.Connection.RemoteIpAddress, ct);

    [HttpPost("{mosqueId:guid}/activate"), Authorize(Roles = Roles.SuperAdmin)]
    public async Task<IActionResult> Activate(Guid mosqueId, MosqueVersionRequest request, CancellationToken ct)
    {
        await mosques.SetActiveAsync(mosqueId, request.Version, true, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    [HttpPost("{mosqueId:guid}/deactivate"), Authorize(Roles = Roles.SuperAdmin)]
    public async Task<IActionResult> Deactivate(Guid mosqueId, MosqueVersionRequest request, CancellationToken ct)
    {
        await mosques.SetActiveAsync(mosqueId, request.Version, false, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }
}
