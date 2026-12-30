namespace QuranCircles.BS.Features.Reports.Models;

public sealed record FilterOption(Guid Id, string Name);
public sealed record ReportChoices(FilterOption[] Circles, FilterOption[] Teachers, FilterOption[] Students, FilterOption[] Levels);
public sealed record ReportFilter(DateOnly? From, DateOnly? To, Guid? CircleId, Guid? TeacherId,
    Guid? StudentId, Guid? LevelId, bool History, int Page, int PageSize);
public sealed record ReportRow(Guid Id, object?[] Cells);
public sealed record ReportMetric(string Label, object? Value);
public sealed record ReportPage(string Mosque, string Title, DateOnly From, DateOnly To, string[] Columns,
    ReportRow[] Items, ReportMetric[] Metrics, string? Note, int Page, int PageSize, int TotalCount)
{
    public string? FilterSummary { get; init; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}
