using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Attendance;

namespace QuranCircles.Api.Features.Attendance;

[ApiController, Authorize(Roles = "Student"), Route("api/v1/student/attendance")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentAttendanceController(AttendanceReadService reads) : ControllerBase
{
    [HttpGet]
    public Task<AttendancePageResponse<AttendanceRecordDetails>> List([FromQuery] AttendancePageQuery q, CancellationToken ct) =>
        reads.SelfListAsync(null, q.Page, q.PageSize, q.FromDate, q.ToDate, q.Status, ct);
    [HttpGet("summary")]
    public Task<AttendanceSummary> Summary([FromQuery] AttendancePageQuery q, CancellationToken ct) =>
        reads.SelfSummaryAsync(null, q.FromDate, q.ToDate, q.Status, ct);
}
