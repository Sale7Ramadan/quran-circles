namespace QuranCircles.Data.Features.Examinations.Models;

public sealed record ExaminationPage(IReadOnlyList<ExaminationSummary> Items, int TotalCount);
