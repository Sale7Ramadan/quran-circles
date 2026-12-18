namespace QuranCircles.BS.Features.Teachers;

public sealed record CreateTeacher(string UserName, string Password, string FullName, short Gender, string? PhoneNumber);
