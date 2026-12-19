namespace QuranCircles.BS.Features.Guardians;

public sealed record GuardianLinkDetails(Guid Id, Guid StudentId, DateTime LinkedAt, GuardianDetails Guardian);
