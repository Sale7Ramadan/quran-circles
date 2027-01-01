using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Students;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateStudentRequest
{
    [Required, MaxLength(50)]
    public string UserName { get; init; } = "";
    [Required, MaxLength(256)]
    public string Password { get; init; } = "";
    [Required, MaxLength(200)]
    public string FullName { get; init; } = "";
    [Required, MaxLength(100)]
    public string FatherName { get; init; } = "";
    [Required, MaxLength(100)]
    public string MotherName { get; init; } = "";
    [Range(1, 2)]
    public short Gender { get; init; }
    [Range(1900, short.MaxValue)]
    public short BirthYear { get; init; }
    [MaxLength(100)]
    public string? Country { get; init; }
    [MaxLength(50)]
    public string? Governorate { get; init; }
    [Range(1, int.MaxValue)]
    public int EducationLevelId { get; init; }
    [MaxLength(20)]
    public string? PhoneNumber { get; init; }
    public Guid? CircleId { get; init; }
}
