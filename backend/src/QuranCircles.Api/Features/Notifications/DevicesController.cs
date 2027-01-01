using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Notifications;

namespace QuranCircles.Api.Features.Notifications;

[ApiController, Authorize(Roles = "Guardian"), Route("api/v1/devices")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DevicesController(DeviceRegistrationService devices) : ControllerBase
{
    [HttpPut("current")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Register(PutDeviceRequest request, CancellationToken ct)
    {
        await devices.RegisterAsync(request.Fid, ct);
        return NoContent();
    }

    [HttpDelete("current")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Unregister(CancellationToken ct)
    {
        await devices.UnregisterAsync(ct);
        return NoContent();
    }
}
