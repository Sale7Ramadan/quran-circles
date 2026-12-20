namespace QuranCircles.Data.Features.Recitations.Models;

public sealed record RecitationFilter(int Page, int PageSize, Guid? EnrollmentId, DateTime? FromDate, DateTime? ToDate);
