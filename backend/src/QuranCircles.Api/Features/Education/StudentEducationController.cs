using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Education;

namespace QuranCircles.Api.Features.Education;

[ApiController, Authorize, Route("api/v1")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentEducationController(StudentEducationService summaries) : ControllerBase
{
    [HttpGet("mosques/{mosqueId:guid}/students/{studentId:guid}/contacts")]
    [Authorize(Roles = "Teacher,Guardian")]
    public Task<StudentContact[]> Contacts(Guid mosqueId, Guid studentId, CancellationToken ct) =>
        summaries.ContactsAsync(mosqueId, studentId, ct);

    [HttpGet("mosques/{mosqueId:guid}/students/{studentId:guid}/summary")]
    [Authorize(Roles = "SuperAdmin,MosqueAdmin,Teacher")]
    public Task<StudentEducationSummary> Get(Guid mosqueId, Guid studentId, [FromQuery] EducationSummaryQuery query, CancellationToken ct) =>
        summaries.GetAsync(mosqueId, studentId, query.EnrollmentId, query.FromDate, query.ToDate, ct);

    [HttpGet("student/summary"), Authorize(Roles = "Student")]
    public Task<StudentEducationSummary> Own([FromQuery] EducationSummaryQuery query, CancellationToken ct) =>
        summaries.OwnAsync(query.EnrollmentId, query.FromDate, query.ToDate, ct);

    [HttpGet("guardian/children/{studentId:guid}/summary"), Authorize(Roles = "Guardian")]
    public Task<StudentEducationSummary> Child(Guid studentId, [FromQuery] EducationSummaryQuery query, CancellationToken ct) =>
        summaries.ChildAsync(studentId, query.EnrollmentId, query.FromDate, query.ToDate, ct);
}
