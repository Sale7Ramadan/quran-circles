namespace QuranCircles.Data.Features.Education.Models;

public sealed record EducationFilter(int Page, int PageSize, Guid? EnrollmentId, DateTime? FromDate, DateTime? ToDate);
