namespace QuranCircles.BS.Features.Teachers;

public sealed record TeacherDetails(Guid Id, Guid UserId, string UserName, string FullName, short Gender,
    string? PhoneNumber, bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt, string? Version,
    Guid MembershipId, DateTime JoinedAt, bool HasPhoto);
