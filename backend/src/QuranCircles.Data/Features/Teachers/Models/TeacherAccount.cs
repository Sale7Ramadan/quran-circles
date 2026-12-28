namespace QuranCircles.Data.Features.Teachers.Models;

public sealed record TeacherAccount
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string FullName { get; init; } = "";
    public TeacherGender Gender { get; init; }
    public string UserName { get; init; } = "";
    public string? PhoneNumber { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public string? ProfileImagePath { get; init; }
    public string? Version { get; init; }
}
