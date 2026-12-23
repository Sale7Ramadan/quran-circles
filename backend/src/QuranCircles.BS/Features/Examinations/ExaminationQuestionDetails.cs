namespace QuranCircles.BS.Features.Examinations;

public sealed record ExaminationQuestionDetails(Guid Id, short QuestionNumber, string? QuestionText,
    decimal? MaxScore, decimal? ObtainedScore, string? Notes);
