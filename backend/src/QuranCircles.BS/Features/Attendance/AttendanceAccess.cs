using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Attendance;
using QuranCircles.Data.Features.Attendance.Models;
using QuranCircles.Data.Features.Education.Models;

namespace QuranCircles.BS.Features.Attendance;

public sealed class AttendanceAccess(IAttendanceRepository records, EducationAccess education, AttendanceTime time)
{
    internal async Task<AttendanceContext> ContextAsync(EducationReader actor, Guid mosqueId, Guid circleId, DateOnly date, CancellationToken ct)
    {
        if (mosqueId == Guid.Empty || circleId == Guid.Empty || date > time.Today)
            throw new EducationException(EducationError.InvalidInput);
        var circle = await records.CircleAsync(actor, mosqueId, circleId, ct) ?? throw new EducationException(EducationError.Missing);
        var session = await records.SessionAsync(circleId, date, ct);
        var schedule = session == null ? await records.ScheduleAsync(circleId, (short)(((int)date.DayOfWeek + 1) % 7), ct) : null;
        TimeOnly? start = session?.StartTime ?? schedule?.StartTime, end = session?.EndTime ?? schedule?.EndTime;
        DateTime? instant = start.HasValue ? time.Instant(date, start.Value) : null;
        var assignment = instant.HasValue ? await records.AssignmentAsync(circleId, session?.CircleTeacherId, instant.Value, ct) : null;
        if (actor.Role == "Teacher" && !circle.ReaderIsCurrentTeacher && assignment?.TeacherUserId != actor.UserId)
            throw new EducationException(EducationError.Missing);
        return new(circle, session, assignment, date, start, end, instant);
    }
    internal bool CanWrite(EducationReader actor, AttendanceContext board) =>
        board.Instant.HasValue && board.Instant.Value <= education.Now && board.Circle.IsCircleActive && board.Circle.IsMosqueActive &&
        board.Assignment is { EndedAt: null, MembershipEndedAt: null, IsActive: true, IsTeacherRole: true } a &&
        a.AssignedAt <= board.Instant && a.JoinedAt <= board.Instant &&
        (actor.Role is "SuperAdmin" or "MosqueAdmin" || (actor.Role == "Teacher" && actor.UserId == a.TeacherUserId));
    internal bool CanWrite(EducationReader actor, AttendanceContext board, EducationContextData row) =>
        CanWrite(actor, board) && !EducationAccess.IsClosed(row) && row.IsStudentActive && row.IsStudentRole && row.MembershipStatus == 1;
    public AttendanceFilter Filter(int page, int size, string? from, string? to, short? status)
    {
        if (page < 1 || size < 1 || size > 100 || (long)(page - 1) * size > int.MaxValue ||
            (status.HasValue && !Enum.IsDefined((AttendanceStatus)status.Value)))
            throw new EducationException(EducationError.InvalidInput);
        DateOnly? first = from == null ? null : time.Date(from), last = to == null ? null : time.Date(to);
        if (first.HasValue && last.HasValue && first >= last) throw new EducationException(EducationError.InvalidInput);
        return new(page, size, first, last, status.HasValue ? (AttendanceStatus)status.Value : null);
    }
    internal static string BlockedReason => "الكتابة تحتاج موعداً بدأ، ومعلماً وتسجيلات وحسابات وجامعاً وحلقة فعالة؛ الفترات المنتهية قراءة فقط.";
}
