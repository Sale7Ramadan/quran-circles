namespace QuranCircles.BS.Features.Teachers;

public sealed record TeacherProfileDetails(Guid Id, Guid UserId, string UserName, string FullName, short Gender,
    string? PhoneNumber, bool IsActive, DateTime CreatedAt, DateTime? UpdatedAt, string? Version);
