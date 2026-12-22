using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Attendance;

namespace QuranCircles.Api.Features.Attendance;

[ApiController, Authorize(Roles = "Guardian"), Route("api/v1/guardian/children/{studentId:guid}/attendance")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class GuardianAttendanceController(AttendanceReadService reads) : ControllerBase
{
    [HttpGet]
    public Task<AttendancePageResponse<AttendanceRecordDetails>> List(Guid studentId, [FromQuery] AttendancePageQuery q, CancellationToken ct) =>
        reads.SelfListAsync(studentId, q.Page, q.PageSize, q.FromDate, q.ToDate, q.Status, ct);
    [HttpGet("summary")]
    public Task<AttendanceSummary> Summary(Guid studentId, [FromQuery] AttendancePageQuery q, CancellationToken ct) =>
        reads.SelfSummaryAsync(studentId, q.FromDate, q.ToDate, q.Status, ct);
}
