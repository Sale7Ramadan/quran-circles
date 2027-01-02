using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.TeacherAttendance;

namespace QuranCircles.Api.Features.TeacherAttendance;

[ApiController, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/v1/mosques/{mosqueId:guid}")]
public sealed class TeacherAttendanceController(TeacherAttendanceService service, TeacherAttendanceReports reports) : ControllerBase
{
    [HttpGet("circles/{circleId:guid}/teacher-attendance/today"), Authorize(Roles = "Teacher")]
    public Task<TeacherToday> Today(Guid mosqueId, Guid circleId, CancellationToken ct) =>
        service.TodayAsync(mosqueId, circleId, ct);

    [HttpPost("circles/{circleId:guid}/teacher-attendance/today"), Authorize(Roles = "Teacher")]
    public Task<TeacherToday> Submit(Guid mosqueId, Guid circleId, TeacherCheckInRequest request, CancellationToken ct) =>
        service.SubmitAsync(mosqueId, circleId, request.Date, request.LessonTopic, HttpContext.Connection.RemoteIpAddress, ct);

    [HttpGet("teacher-attendance/report"), Authorize(Roles = Roles.SuperAdmin + "," + "MosqueAdmin")]
    public Task<TeacherAttendanceReport> Report(Guid mosqueId, CancellationToken ct, string? period = null,
        string? date = null, Guid? teacherId = null, int page = 1, int pageSize = 30) =>
        reports.ReadAsync(mosqueId, period, date, teacherId, page, pageSize, ct);
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TeacherCheckInRequest(DateOnly Date, [Required, MaxLength(TeacherAttendanceService.TopicLimit)] string LessonTopic);
