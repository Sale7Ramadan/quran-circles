namespace QuranCircles.BS.Features.Students;

public sealed record StudentDetails(Guid Id, Guid UserId, string UserName, string FullName,
    string FatherName, string MotherName, short Gender, short BirthYear, string? Country, string? Governorate,
    int EducationLevelId, string EducationLevelName, bool IsEducationLevelActive,
    string? PhoneNumber, bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt, string? Version,
    Guid MembershipId, Guid MosqueId, short Status, DateTime JoinedAt, DateTime? EndedAt);
