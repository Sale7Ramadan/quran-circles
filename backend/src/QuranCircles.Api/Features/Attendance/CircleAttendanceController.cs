using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Attendance;

namespace QuranCircles.Api.Features.Attendance;

[ApiController, Authorize(Roles = "SuperAdmin,MosqueAdmin,Teacher")]
[Route("api/v1/mosques/{mosqueId:guid}/circles/{circleId:guid}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CircleAttendanceController(AttendanceService attendance, AttendanceReadService reads) : ControllerBase
{
    [HttpGet("attendance")]
    public Task<AttendanceBoard> Board(Guid mosqueId, Guid circleId, [FromQuery, Required] string date,
        [FromQuery, Range(1, int.MaxValue)] int page = 1, [FromQuery, Range(1, 100)] int pageSize = 30, CancellationToken ct = default) =>
        reads.BoardAsync(mosqueId, circleId, date, page, pageSize, ct);

    [HttpPatch("attendance")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Save(Guid mosqueId, Guid circleId, [FromQuery, Required] string date, SaveAttendanceRequest request, CancellationToken ct)
    {
        await attendance.SaveAsync(mosqueId, circleId, date,
            request.Students.Select(s => new AttendanceChange(s.StudentId, s.Status, s.Notes, s.NotesSupplied, s.Version)).ToArray(),
            HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }
    [HttpDelete("attendance/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid mosqueId, Guid circleId, Guid id, EducationVersionRequest request, CancellationToken ct)
    {
        await attendance.DeleteAsync(mosqueId, circleId, id, request.Version, HttpContext.Connection.RemoteIpAddress, ct);
        return NoContent();
    }
    [HttpGet("sessions")]
    public Task<AttendancePageResponse<AttendanceSessionDetails>> Sessions(Guid mosqueId, Guid circleId,
        [FromQuery] AttendancePageQuery query, CancellationToken ct) =>
        reads.SessionsAsync(mosqueId, circleId, query.Page, query.PageSize, query.FromDate, query.ToDate, ct);
    [HttpGet("attendance/summary")]
    public Task<AttendanceSummary> Summary(Guid mosqueId, Guid circleId, [FromQuery] AttendancePageQuery query, CancellationToken ct) =>
        reads.SummaryAsync(mosqueId, circleId, query.FromDate, query.ToDate, ct);
}
