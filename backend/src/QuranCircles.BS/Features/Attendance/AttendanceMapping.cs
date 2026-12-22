using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Attendance;
using QuranCircles.Data.Features.Attendance.Models;

namespace QuranCircles.BS.Features.Attendance;

internal static class AttendanceMapping
{
    public static AttendanceSessionDetails Session(CircleSession s) => new(s.Id, s.CircleId, s.CircleTeacherId,
        s.SessionDate, s.StartTime, s.EndTime, s.CreatedAt);
    public static AttendancePageResponse<T> Page<T>(IReadOnlyList<T> rows, int count, int page, int size)
    {
        var pages = (int)Math.Ceiling(count / (double)size);
        return new(rows, page, size, count, pages, page < pages, page > 1);
    }
    public static AttendanceSummary Summary(AttendanceCounts c)
    {
        int total = c.Present + c.Absent + c.Excused;
        return new(c.Present, c.Absent, c.Excused, total, total == 0 ? null : Math.Round(100m * c.Present / total, 2));
    }
    public static AttendanceRecordDetails Record(AttendanceEntry e) => new(e.Record.Id, e.Context.StudentId,
        e.Context.MosqueId, e.Context.CircleId, e.Context.CircleName, e.Context.EnrollmentId, e.Context.AssignmentId,
        e.Context.TeacherName, e.Session.SessionDate, e.Session.StartTime, e.Session.EndTime, (short)e.Record.Status,
        e.Record.Notes, EducationAccess.IsClosed(e.Context), e.Record.Version);
}
