using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;

namespace QuranCircles.Api.Features.Accounts;

[ApiController, Authorize(Roles = "Teacher,Student,Guardian"), Route("api/v1/users/me")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PersonalUsersController(AccountService accounts) : ControllerBase
{
    [HttpPatch("phone")]
    public Task<UserPhoneDetails> Phone(ChangePhoneRequest request, CancellationToken ct) =>
        accounts.ChangePhoneAsync(request.Version, request.PhoneNumber, HttpContext.Connection.RemoteIpAddress, ct);
}
