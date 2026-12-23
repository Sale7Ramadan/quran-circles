namespace QuranCircles.Data.Features.Examinations.Models;

public sealed record ExaminationFilter(int Page, int PageSize, Guid? EnrollmentId, DateTime? FromDate,
    DateTime? ToDate, ExaminationResult? Result);
