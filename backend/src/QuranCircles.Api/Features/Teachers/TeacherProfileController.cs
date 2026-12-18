using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Teachers;

namespace QuranCircles.Api.Features.Teachers;

[ApiController, Authorize(Roles = "Teacher"), Route("api/v1/teacher")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TeacherProfileController(TeacherService teachers, TeacherMembershipService memberships) : ControllerBase
{
    [HttpGet("profile")]
    public Task<TeacherProfileDetails> Profile(CancellationToken ct) => teachers.ProfileAsync(ct);

    [HttpGet("mosques")]
    public Task<IReadOnlyList<TeacherMosqueDetails>> Mosques(CancellationToken ct) => memberships.MyMosquesAsync(ct);
}
