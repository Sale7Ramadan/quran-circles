namespace QuranCircles.BS.Features.Attendance;

public sealed record AttendanceSummary(int Present, int Absent, int Excused, int Recorded, decimal? AttendanceRate);
