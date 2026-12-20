namespace QuranCircles.Data.Features.Revisions.Models;

public sealed record RevisionPage(IReadOnlyList<RevisionSummary> Items, int TotalCount);
