namespace QuranCircles.BS.Features.Examinations;

public sealed record ReplaceExamination(string Title, DateTimeOffset ExaminationAt, short Result,
    string? Notes, IReadOnlyList<ExaminationQuestionInput> Questions);
