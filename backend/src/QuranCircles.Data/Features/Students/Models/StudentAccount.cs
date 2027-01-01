namespace QuranCircles.Data.Features.Students.Models;

public sealed record StudentAccount
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string UserName { get; init; } = "";
    public string FullName { get; init; } = "";
    public string FatherName { get; init; } = "";
    public string MotherName { get; init; } = "";
    public StudentGender Gender { get; init; }
    public short BirthYear { get; init; }
    public string? Country { get; init; }
    public string? Governorate { get; init; }
    public int EducationLevelId { get; init; }
    public string EducationLevelName { get; init; } = "";
    public bool IsEducationLevelActive { get; init; }
    public string? PhoneNumber { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public string? Version { get; init; }
}
