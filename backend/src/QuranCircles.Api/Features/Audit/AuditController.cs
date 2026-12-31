using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Audit;
using QuranCircles.BS.Features.Audit.Models;

namespace QuranCircles.Api.Features.Audit;

[ApiController, Authorize(Roles = "SuperAdmin,MosqueAdmin")]
[Route("api/v1")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuditController(AuditReadService audit) : ControllerBase
{
    [HttpGet("audit-logs"), Authorize(Roles = "SuperAdmin")]
    public Task<AuditPage> List([FromQuery] Guid? mosqueId, [FromQuery] AuditRequest request, CancellationToken ct) =>
        audit.ListAsync(mosqueId, request.Filter(), ct);

    [HttpGet("audit-logs/{id:long}"), Authorize(Roles = "SuperAdmin")]
    public Task<AuditDetails> Detail(long id, CancellationToken ct) => audit.GetAsync(null, id, ct);

    [HttpGet("mosques/{mosqueId:guid}/audit-logs")]
    public Task<AuditPage> MosqueList(Guid mosqueId, [FromQuery] AuditRequest request, CancellationToken ct) =>
        audit.ListAsync(mosqueId, request.Filter(), ct);

    [HttpGet("mosques/{mosqueId:guid}/audit-logs/{id:long}")]
    public Task<AuditDetails> MosqueDetail(Guid mosqueId, long id, CancellationToken ct) =>
        audit.GetAsync(mosqueId, id, ct);
}
