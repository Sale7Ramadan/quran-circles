namespace QuranCircles.BS.Features.Examinations;

public sealed record ExaminationQuestionInput(short QuestionNumber, string? QuestionText,
    decimal? MaxScore, decimal? ObtainedScore, string? Notes);
