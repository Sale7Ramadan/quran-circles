using QuranCircles.Api.Features.Files;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Mosques;

namespace QuranCircles.Api.Features.Mosques;

[ApiController, Authorize, Route("api/v1/mosques")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MosquesController(MosqueService mosques) : ControllerBase
{
    private const string Administrators = Roles.SuperAdmin + ",MosqueAdmin";

    [HttpGet("{mosqueId:guid}/logo"), Authorize(Roles = Administrators + ",Teacher,Student,Guardian")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "image/webp")]
    public async Task<IActionResult> GetLogo(Guid mosqueId, CancellationToken ct) =>
        File(await mosques.OpenLogoAsync(mosqueId, ct), "image/webp");

    [HttpPut("{mosqueId:guid}/logo"), Authorize(Roles = Administrators), Consumes("multipart/form-data")]
    [RequestSizeLimit(ImageUploadRequest.RequestLimit), EnableRateLimiting(ImageUploadRequest.Policy)]
    public Task<MosqueDetails> UploadLogo(Guid mosqueId, [FromHeader(Name = "X-Record-Version")] uint version,
        [FromForm] ImageUploadRequest request, CancellationToken ct) =>
        request.ReadAsync(Request.Form, file => mosques.ChangeLogoAsync(mosqueId, version,
            file, HttpContext.Connection.RemoteIpAddress, ct));

    [HttpDelete("{mosqueId:guid}/logo"), Authorize(Roles = Administrators)]
    public Task<MosqueDetails> DeleteLogo(Guid mosqueId, [FromHeader(Name = "X-Record-Version")] uint version, CancellationToken ct) =>
        mosques.ChangeLogoAsync(mosqueId, version, null, HttpContext.Connection.RemoteIpAddress, ct);

    [HttpGet, Authorize(Roles = Administrators)]
    public Task<MosqueListResponse> List([FromQuery] MosqueListQuery query, CancellationToken ct) =>
        mosques.ListAsync(query.Page, query.PageSize, query.Search, query.IsActive,
            query.SortBy, query.SortDirection == "desc", ct);

    [HttpGet("{mosqueId:guid}"), Authorize(Roles = Administrators)]
    public Task<MosqueDetails> Get(Guid mosqueId, CancellationToken ct) => mosques.GetAsync(mosqueId, ct);

    [HttpPost, Authorize(Roles = Roles.SuperAdmin)]
    [ProducesResponseType<MosqueDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<MosqueDetails>> Create(CreateMosqueRequest request, CancellationToken ct)
    {
        var created = await mosques.CreateAsync(new CreateMosque(request.Name, request.Description,
            request.Address, request.PhoneNumber), request.IsActive, HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Get), new { mosqueId = created.Id }, created);
    }

    [HttpPatch("{mosqueId:guid}"), Authorize(Roles = Administrators)]
    public Task<MosqueDetails> Patch(Guid mosqueId, PatchMosqueRequest request, CancellationToken ct) =>
        mosques.PatchAsync(mosqueId, request.Version, request.Changes, HttpContext.Connection.RemoteIpAddress, ct);

    [HttpPost("{mosqueId:guid}/activate"), Authorize(Roles = Roles.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid mosqueId, MosqueVersionRequest request, CancellationToken ct)
    {
        await mosques.SetActiveAsync(mosqueId, request.Version, true, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    [HttpPost("{mosqueId:guid}/deactivate"), Authorize(Roles = Roles.SuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid mosqueId, MosqueVersionRequest request, CancellationToken ct)
    {
        await mosques.SetActiveAsync(mosqueId, request.Version, false, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }
}
