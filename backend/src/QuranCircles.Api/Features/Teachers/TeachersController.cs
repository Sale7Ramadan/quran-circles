using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QuranCircles.Api.Authentication;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Teachers;

namespace QuranCircles.Api.Features.Teachers;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin")]
[Route("api/v1/mosques/{mosqueId:guid}/teachers")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TeachersController(TeacherService teachers, TeacherMembershipService memberships) : ControllerBase
{
    [HttpGet]
    public Task<TeacherListResponse> List(Guid mosqueId, [FromQuery] TeacherListQuery query, CancellationToken ct) =>
        teachers.ListAsync(mosqueId, query.Page, query.PageSize, query.Search, query.IsActive,
            query.Gender, query.SortBy, query.SortDirection == "desc", ct);

    [HttpGet("{teacherId:guid}")]
    public Task<TeacherDetails> Get(Guid mosqueId, Guid teacherId, CancellationToken ct) =>
        teachers.GetAsync(mosqueId, teacherId, ct);

    [HttpPost]
    public async Task<ActionResult<TeacherDetails>> Create(Guid mosqueId, CreateTeacherRequest request, CancellationToken ct)
    {
        var created = await teachers.CreateAsync(mosqueId, new CreateTeacher(request.UserName,
            request.Password, request.FullName, request.Gender, request.PhoneNumber),
            HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Get), new { mosqueId, teacherId = created.Id }, created);
    }

    [HttpPatch("{teacherId:guid}")]
    public Task<TeacherDetails> Patch(Guid mosqueId, Guid teacherId, PatchTeacherRequest request, CancellationToken ct) =>
        teachers.PatchAsync(mosqueId, teacherId, request.Version, request.Changes,
            HttpContext.Connection.RemoteIpAddress, ct);

    [HttpPost("link"), EnableRateLimiting(AccountLimits.TeacherLink)]
    public async Task<ActionResult<TeacherDetails>> Link(Guid mosqueId, LinkTeacherRequest request, CancellationToken ct)
    {
        var linked = await memberships.LinkAsync(mosqueId, request.UserName, request.RelationshipConfirmed,
            HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Get), new { mosqueId, teacherId = linked.Id }, linked);
    }

    [HttpDelete("{teacherId:guid}")]
    public async Task<IActionResult> End(Guid mosqueId, Guid teacherId, EndTeacherMembershipRequest request, CancellationToken ct)
    {
        await memberships.EndAsync(mosqueId, teacherId, request.MembershipId, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }
}
