namespace QuranCircles.Data.Features.Guardians.Models;

public sealed record GuardianPage(IReadOnlyList<GuardianAccount> Items, int TotalCount);
