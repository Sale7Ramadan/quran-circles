namespace QuranCircles.Data.Features.Recitations;

public sealed record RecitationPage(IReadOnlyList<RecitationSummary> Items, int TotalCount);
