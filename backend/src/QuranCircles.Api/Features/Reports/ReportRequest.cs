using QuranCircles.BS.Features.Reports.Models;

namespace QuranCircles.Api.Features.Reports;

public sealed class ReportRequest
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public Guid? CircleId { get; init; }
    public Guid? LevelId { get; init; }
    public Guid? TeacherId { get; init; }
    public Guid? StudentId { get; init; }
    public bool History { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 30;

    public ReportFilter Filter() => new(From, To, CircleId, TeacherId, StudentId, LevelId, History, Page, PageSize);
}
