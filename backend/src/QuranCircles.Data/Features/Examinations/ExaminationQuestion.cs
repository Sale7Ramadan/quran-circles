namespace QuranCircles.Data.Features.Examinations;

public sealed class ExaminationQuestion
{
    public Guid Id { get; set; }
    public Guid ExaminationId { get; set; }
    public short QuestionNumber { get; set; }
    public string? QuestionText { get; set; }
    public decimal? MaxScore { get; set; }
    public decimal? ObtainedScore { get; set; }
    public string? Notes { get; set; }
}
