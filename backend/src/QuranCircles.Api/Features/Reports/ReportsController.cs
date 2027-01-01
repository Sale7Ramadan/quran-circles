using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Reports;
using QuranCircles.BS.Features.Reports.Models;

namespace QuranCircles.Api.Features.Reports;

[ApiController, Authorize(Roles = "SuperAdmin,MosqueAdmin,Teacher,Student,Guardian")]
[Route("api/v1/mosques/{mosqueId:guid}/reports")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ReportsController(ReportService reports) : ControllerBase
{
    [HttpGet("options"), Authorize(Roles = "SuperAdmin,MosqueAdmin")]
    [ProducesResponseType<ReportChoices>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Options(Guid mosqueId, CancellationToken ct) =>
        Ok(await reports.OptionsAsync(mosqueId, ct));

    [HttpGet("{reportType}")]
    public Task<ReportPage> Read(Guid mosqueId, string reportType, [FromQuery] ReportRequest request, CancellationToken ct) =>
        reports.GetAsync(mosqueId, reportType, request.Filter(), false, ct);

    [HttpGet("{reportType}/export"), Authorize(Roles = "SuperAdmin,MosqueAdmin,Teacher")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/pdf",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task<IActionResult> Export(Guid mosqueId, string reportType, [FromQuery] ReportRequest request,
        [FromQuery] string format, CancellationToken ct)
    {
        if (format is not ("pdf" or "xlsx")) return BadRequest();
        var report = await reports.GetAsync(mosqueId, reportType, request.Filter(), true, ct);
        var file = $"{reportType}-{report.From:yyyy-MM-dd}-{report.To:yyyy-MM-dd}.{format}";
        return format == "pdf"
            ? File(ReportExport.Pdf(report, ct), "application/pdf", file)
            : File(ReportExport.Excel(report, ct), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", file);
    }
}
