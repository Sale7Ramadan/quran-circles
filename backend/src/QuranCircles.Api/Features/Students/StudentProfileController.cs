using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Students;

namespace QuranCircles.Api.Features.Students;

[ApiController, Authorize(Roles = "Student"), Route("api/v1/student")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentProfileController(StudentService students) : ControllerBase
{
    [HttpGet("profile")]
    public Task<StudentDetails> Profile(CancellationToken ct) => students.ProfileAsync(ct);
}
