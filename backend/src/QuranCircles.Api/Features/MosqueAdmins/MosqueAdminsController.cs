using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.MosqueAdmins;

namespace QuranCircles.Api.Features.MosqueAdmins;

[ApiController, Authorize(Roles = Roles.SuperAdmin), Route("api/v1/mosque-admins")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MosqueAdminsController(MosqueAdminAccountService admins) : ControllerBase
{
    [HttpGet]
    public Task<MosqueAdminListResponse> List([FromQuery] MosqueAdminListQuery query, CancellationToken ct) =>
        admins.ListAsync(query.Page, query.PageSize, query.Search, query.IsActive,
            query.SortBy, query.SortDirection == "desc", ct);

    [HttpGet("{adminId:guid}")]
    public Task<MosqueAdminDetails> Get(Guid adminId, CancellationToken ct) => admins.GetAsync(adminId, ct);

    [HttpPost]
    [ProducesResponseType<MosqueAdminDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<MosqueAdminDetails>> Create(CreateMosqueAdminRequest request, CancellationToken ct)
    {
        var created = await admins.CreateAsync(request.UserName, request.Password, request.PhoneNumber,
            HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Get), new { adminId = created.Id }, created);
    }

    [HttpPatch("{adminId:guid}")]
    public Task<MosqueAdminDetails> Patch(Guid adminId, PatchMosqueAdminRequest request, CancellationToken ct) =>
        admins.PatchAsync(adminId, request.Version, request.Changes, HttpContext.Connection.RemoteIpAddress, ct);
}
