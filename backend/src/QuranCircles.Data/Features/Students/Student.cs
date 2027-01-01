namespace QuranCircles.Data.Features.Students;

public sealed class Student
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string FullName { get; set; } = "";
    public string FatherName { get; set; } = "";
    public string MotherName { get; set; } = "";
    public StudentGender Gender { get; set; }
    public short BirthYear { get; set; }
    public string? Country { get; set; }
    public string? Governorate { get; set; }
    public int EducationLevelId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public uint Version { get; set; }
}
