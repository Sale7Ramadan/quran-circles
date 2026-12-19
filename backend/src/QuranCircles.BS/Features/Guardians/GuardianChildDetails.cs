namespace QuranCircles.BS.Features.Guardians;

public sealed record GuardianChildDetails(Guid Id, Guid LinkId, DateTime LinkedAt, string FullName,
    short Gender, short BirthYear, string? Country, string EducationLevelName,
    Guid MosqueId, string MosqueName, Guid MembershipId, short Status,
    Guid? CircleId, string? CircleName, bool? IsCircleActive);
