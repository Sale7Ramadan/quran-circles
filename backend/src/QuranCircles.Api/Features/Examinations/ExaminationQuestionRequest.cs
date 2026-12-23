using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using QuranCircles.BS.Features.Education;

namespace QuranCircles.Api.Features.Examinations;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ExaminationQuestionRequest
{
    [Range(1, short.MaxValue)] public short QuestionNumber { get; init; }
    [MaxLength(EducationAccess.MaxTextLength)] public string? QuestionText { get; init; }
    public decimal? MaxScore { get; init; }
    public decimal? ObtainedScore { get; init; }
    [MaxLength(EducationAccess.MaxTextLength)] public string? Notes { get; init; }
}
