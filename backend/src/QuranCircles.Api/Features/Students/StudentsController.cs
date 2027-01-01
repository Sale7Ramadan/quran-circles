using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Students;

namespace QuranCircles.Api.Features.Students;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin")]
[Route("api/v1/mosques/{mosqueId:guid}/students")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentsController(StudentService students, StudentMembershipService memberships) : ControllerBase
{
    [HttpGet]
    public Task<StudentListResponse> List(Guid mosqueId, [FromQuery] StudentListQuery query, CancellationToken ct) =>
        students.ListAsync(mosqueId, query.Page, query.PageSize, query.Search, query.IsActive, query.Gender,
            query.EducationLevelId, query.CircleId, query.LevelId, query.Status, query.Country,
            query.UnenrolledOnly, query.SortBy, query.SortDirection == "desc", ct);

    [HttpGet("{studentId:guid}")]
    public Task<StudentDetails> Get(Guid mosqueId, Guid studentId, CancellationToken ct) =>
        students.GetAsync(mosqueId, studentId, ct);

    [HttpPost]
    [ProducesResponseType<StudentDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentDetails>> Create(Guid mosqueId, CreateStudentRequest request, CancellationToken ct)
    {
        var created = await students.CreateAsync(mosqueId, new CreateStudent(request.UserName,
            request.Password, request.FullName, request.FatherName, request.MotherName, request.Gender,
            request.BirthYear, request.Country, request.Governorate, request.EducationLevelId,
            request.PhoneNumber, request.CircleId),
            HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Get), new { mosqueId, studentId = created.Id }, created);
    }

    [HttpPatch("{studentId:guid}")]
    public Task<StudentDetails> Patch(Guid mosqueId, Guid studentId, PatchStudentRequest request, CancellationToken ct) =>
        students.PatchAsync(mosqueId, studentId, request.Version, request.Changes, HttpContext.Connection.RemoteIpAddress, ct);

    [HttpDelete("{studentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> End(Guid mosqueId, Guid studentId, StudentMembershipRequest request, CancellationToken ct)
    {
        await memberships.EndAsync(mosqueId, studentId, request.MembershipId, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }

    [HttpPost("{studentId:guid}/reactivate")]
    [ProducesResponseType<StudentDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentDetails>> Reactivate(Guid mosqueId, Guid studentId,
        StudentMembershipRequest request, CancellationToken ct)
    {
        var created = await memberships.ReactivateAsync(mosqueId, studentId, request.MembershipId,
            HttpContext.Connection.RemoteIpAddress, ct);
        return CreatedAtAction(nameof(Get), new { mosqueId, studentId }, created);
    }
}
