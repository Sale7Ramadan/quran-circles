using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace QuranCircles.Api.Features.Students;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PatchStudentRequest
{
    private readonly Dictionary<string, object?> changes = [];
    public required string? Version { get; init; }

    [MaxLength(200)]
    public string? FullName
    {
        get => changes.GetValueOrDefault("fullName") as string;
        init => changes["fullName"] = value;
    }
    [MaxLength(100)]
    public string? FatherName
    {
        get => changes.GetValueOrDefault("fatherName") as string;
        init => changes["fatherName"] = value;
    }
    [MaxLength(100)]
    public string? MotherName
    {
        get => changes.GetValueOrDefault("motherName") as string;
        init => changes["motherName"] = value;
    }
    [Range(1900, short.MaxValue)]
    public short? BirthYear
    {
        get => changes.GetValueOrDefault("birthYear") as short?;
        init => changes["birthYear"] = value;
    }
    [MaxLength(100)]
    public string? Country
    {
        get => changes.GetValueOrDefault("country") as string;
        init => changes["country"] = value;
    }
    [MaxLength(50)]
    public string? Governorate
    {
        get => changes.GetValueOrDefault("governorate") as string;
        init => changes["governorate"] = value;
    }
    [Range(1, int.MaxValue)]
    public int? EducationLevelId
    {
        get => changes.GetValueOrDefault("educationLevelId") as int?;
        init => changes["educationLevelId"] = value;
    }
    [MaxLength(50)]
    public string? UserName
    {
        get => changes.GetValueOrDefault("userName") as string;
        init => changes["userName"] = value;
    }
    [MaxLength(20)]
    public string? PhoneNumber
    {
        get => changes.GetValueOrDefault("phoneNumber") as string;
        init => changes["phoneNumber"] = value;
    }
    [JsonIgnore]
    public IReadOnlyDictionary<string, object?> Changes => changes;
}
