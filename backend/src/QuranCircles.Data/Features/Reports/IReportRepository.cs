using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Reports.Models;

namespace QuranCircles.Data.Features.Reports;

public interface IReportRepository
{
    Task<ReportOptions?> OptionsAsync(EducationReader reader, Guid mosqueId, CancellationToken ct);
    Task<ReportData?> ReadAsync(ReportQuery query, CancellationToken ct);
}
