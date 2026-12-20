namespace QuranCircles.Data.Features.Recitations;

public sealed record RecitationFilter(int Page, int PageSize, Guid? EnrollmentId, DateTime? FromDate, DateTime? ToDate);
