namespace QuranCircles.Data.Features.Guardians;

public sealed record GuardianPage(IReadOnlyList<GuardianAccount> Items, int TotalCount);
