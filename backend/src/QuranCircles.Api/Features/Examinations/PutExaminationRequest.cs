using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using QuranCircles.Api.Features.Education;
using QuranCircles.BS.Features.Education;
using QuranCircles.BS.Features.Examinations;

namespace QuranCircles.Api.Features.Examinations;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class PutExaminationRequest
{
    [Range(typeof(uint), "1", "4294967295")] public required uint Version { get; init; }
    [Required, MaxLength(ExaminationService.MaxTitleLength)] public string Title { get; init; } = "";
    [Required, JsonConverter(typeof(OffsetInstantConverter))] public DateTimeOffset? ExaminationAt { get; init; }
    [Range(1, 2)] public short Result { get; init; }
    [MaxLength(EducationAccess.MaxTextLength)] public string? Notes { get; init; }
    [Required, MinLength(1), MaxLength(ExaminationService.MaxQuestions)]
    public List<ExaminationQuestionRequest> Questions { get; init; } = [];
}
