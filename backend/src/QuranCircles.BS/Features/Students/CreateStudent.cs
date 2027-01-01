namespace QuranCircles.BS.Features.Students;

public sealed record CreateStudent(string UserName, string Password, string FullName,
    string FatherName, string MotherName, short Gender, short BirthYear, string? Country, string? Governorate,
    int EducationLevelId, string? PhoneNumber, Guid? CircleId);
