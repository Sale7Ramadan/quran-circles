namespace QuranCircles.BS.Features.Attendance;

public sealed record AttendanceChange(Guid StudentId, short Status, string? Notes, bool NotesSupplied, uint? Version);
