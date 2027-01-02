using System.Net;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Attendance;
using QuranCircles.BS.Features.Audit.Models;
using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Attendance;
using QuranCircles.Data.Features.Attendance.Models;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.TeacherAttendance;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.TeacherAttendance;

public sealed class TeacherAttendanceService(ITeacherAttendanceRepository teacherAttendance, IAttendanceRepository attendance,
    EducationAccess access, AttendanceTime time, IUnitOfWork work)
{
    public const int TopicLimit = 300;

    public async Task<TeacherToday> TodayAsync(Guid mosqueId, Guid circleId, CancellationToken ct)
    {
        var actor = access.Reader("Teacher");
        var now = access.Now;
        await CurrentAssignmentAsync(actor, mosqueId, circleId, now, ct);
        var date = time.LocalDate(now);
        return Receipt(await teacherAttendance.FindAsync(circleId, date, ct), actor.UserId, date);
    }

    public Task<TeacherToday> SubmitAsync(Guid mosqueId, Guid circleId, DateOnly requestedDate, string? lessonTopic, IPAddress? ip, CancellationToken ct) =>
        access.TransactionAsync(async () =>
        {
            if (lessonTopic?.Trim() is not { Length: > 0 and <= TopicLimit } topic)
                throw new EducationException(EducationError.InvalidInput, "اكتب موضوع الدرس بما لا يزيد على ٣٠٠ حرف.");
            var actor = await access.LockActorAsync(ct);
            if (actor.Role != "Teacher") throw new AccountException(AccountError.Forbidden);
            _ = await attendance.CircleAsync(actor, mosqueId, circleId, ct) ?? throw new EducationException(EducationError.Missing);
            await attendance.LockCircleAsync(mosqueId, circleId, ct);
            var now = access.Now;
            var assignment = await CurrentAssignmentAsync(actor, mosqueId, circleId, now, ct);
            var date = time.LocalDate(now);
            if (requestedDate != date)
                throw new EducationException(EducationError.Conflict, "تغيّر اليوم. حدّث شاشة الحضور.");
            var existing = await teacherAttendance.FindAsync(circleId, date, ct);
            if (existing != null)
            {
                if (existing.SubmittedByUserId == actor.UserId && existing.LessonTopic == topic)
                    return Receipt(existing, actor.UserId, date);
                throw new EducationException(EducationError.Conflict, "حضور هالحلقة مسجّل اليوم.");
            }

            var entry = new TeacherCheckIn
            {
                Id = Guid.NewGuid(), CircleId = circleId, CircleTeacherId = assignment.Id,
                SubmittedByUserId = actor.UserId, Date = date, LessonTopic = topic, SubmittedAt = now
            };
            teacherAttendance.Add(entry);
            access.Append(actor.UserId, mosqueId, entry.Id, nameof(TeacherCheckIn), AuditAction.TeacherCheckInRecorded,
                null, new SessionAudit(CircleId: circleId, CircleTeacherId: assignment.Id, SessionDate: date), ip);
            await work.SaveChangesAsync(ct);
            return Receipt(entry, actor.UserId, date);
        }, ct);

    private async Task<AttendanceAssignmentData> CurrentAssignmentAsync(EducationReader actor, Guid mosqueId,
        Guid circleId, DateTime now, CancellationToken ct)
    {
        var circle = await attendance.CircleAsync(actor, mosqueId, circleId, ct);
        if (circle is not { ReaderIsCurrentTeacher: true }) throw new EducationException(EducationError.Missing);
        var assignment = await attendance.AssignmentAsync(circleId, null, now, ct);
        if (!circle.IsCircleActive || !circle.IsMosqueActive
            || assignment is not { EndedAt: null, MembershipEndedAt: null, IsActive: true, IsTeacherRole: true }
            || assignment.TeacherUserId != actor.UserId || assignment.JoinedAt > now)
            throw new EducationException(EducationError.Conflict, "تسجيل الحضور متاح لمعلّم الحلقة الفعّالة.");
        return assignment;
    }

    private static TeacherToday Receipt(TeacherCheckIn? entry, Guid userId, DateOnly date) =>
        entry?.SubmittedByUserId == userId
            ? new(date, false, entry.LessonTopic, entry.SubmittedAt)
            : new(date, entry == null, null, null);
}
