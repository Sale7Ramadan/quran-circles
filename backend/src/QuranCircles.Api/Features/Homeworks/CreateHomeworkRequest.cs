using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using QuranCircles.BS.Features.Education;

namespace QuranCircles.Api.Features.Homeworks;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CreateHomeworkRequest
{
    [Range(1, 30)] public short JuzNumber { get; init; }
    [Range(1, 604)] public short FromPage { get; init; }
    [Range(1, 604)] public short ToPage { get; init; }
    [MaxLength(EducationAccess.MaxTextLength)] public string? Description { get; init; }
    public DateOnly? DueDate { get; init; }
}
