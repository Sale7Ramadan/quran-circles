using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Circles;

namespace QuranCircles.Api.Features.Circles;

[ApiController, Authorize(Roles = Roles.SuperAdmin + ",MosqueAdmin")]
[Route("api/v1/mosques/{mosqueId:guid}/circles/{circleId:guid}/schedules")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CircleSchedulesController(CircleScheduleService schedules) : ControllerBase
{
    [HttpGet]
    public Task<CircleSchedulesResponse> Get(Guid mosqueId, Guid circleId, CancellationToken ct) =>
        schedules.GetAsync(mosqueId, circleId, ct);

    [HttpPut]
    public Task<CircleSchedulesResponse> Replace(Guid mosqueId, Guid circleId,
        ReplaceCircleSchedulesRequest request, CancellationToken ct) =>
        schedules.ReplaceAsync(mosqueId, circleId, request.Version,
            request.Schedules.Select(s => s == null ? null! :
                new CircleScheduleInput(s.DayOfWeek, s.StartTime, s.EndTime)).ToArray(),
            HttpContext.Connection.RemoteIpAddress, ct);
}
