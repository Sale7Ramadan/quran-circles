namespace QuranCircles.Data.Features.Attendance.Models;

public sealed record AttendanceFilter(int Page, int PageSize, DateOnly? FromDate, DateOnly? ToDate, AttendanceStatus? Status);
