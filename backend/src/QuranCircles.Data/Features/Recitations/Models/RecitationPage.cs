namespace QuranCircles.Data.Features.Recitations.Models;

public sealed record RecitationPage(IReadOnlyList<RecitationSummary> Items, int TotalCount);
