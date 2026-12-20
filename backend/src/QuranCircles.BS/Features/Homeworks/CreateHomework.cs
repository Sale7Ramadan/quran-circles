namespace QuranCircles.BS.Features.Homeworks;

public sealed record CreateHomework(short JuzNumber, short FromPage, short ToPage, DateOnly? DueDate, string? Description);
