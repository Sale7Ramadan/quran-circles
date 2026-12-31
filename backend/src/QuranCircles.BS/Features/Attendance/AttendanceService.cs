using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Education;
using QuranCircles.BS.Features.Notifications;
using QuranCircles.Data.Features.Attendance;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Notifications;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Attendance;

public sealed class AttendanceService(IAttendanceRepository records, AttendanceAccess access, AttendanceTime time,
    EducationAccess education, NotificationService notifications, IUnitOfWork work)
{
    public Task SaveAsync(Guid mosqueId, Guid circleId, string? date, IReadOnlyList<AttendanceChange> changes,
        IPAddress? ip, CancellationToken ct) => education.TransactionAsync(async () =>
    {
        if (changes.Count is < 1 or > 100 || changes.Any(c => c.StudentId == Guid.Empty ||
                !Enum.IsDefined((AttendanceStatus)c.Status) || c.Version == 0) ||
            changes.Select(c => c.StudentId).Distinct().Count() != changes.Count)
            throw new EducationException(EducationError.InvalidInput);
        var actor = await education.LockActorAsync(ct);
        // The existing role-assignment guard serializes relationship-changing writers.
        // Circle locking also serializes the first session/absent attendance row.
        _ = await records.CircleAsync(actor, mosqueId, circleId, ct) ?? throw new EducationException(EducationError.Missing);
        await records.LockCircleAsync(mosqueId, circleId, ct);
        var board = await access.ContextAsync(actor, mosqueId, circleId, time.Date(date), ct);
        if (!access.CanWrite(actor, board)) throw new EducationException(EducationError.Conflict, AttendanceAccess.BlockedReason);
        var ids = changes.Select(c => c.StudentId).Order().ToArray();
        var roster = await records.RosterAsync(actor, circleId, board.Assignment!.Id, board.Instant!.Value,
            board.Session?.Id, ids, 1, 100, ct);
        if (roster.TotalCount != ids.Length) throw new EducationException(EducationError.Conflict, "أحد الطلاب غير مسجل في الحلقة وقت الجلسة.");
        var rows = roster.Items.ToDictionary(r => r.Context.StudentId);
        foreach (var input in changes)
        {
            var row = rows[input.StudentId];
            if (!access.CanWrite(actor, board, row.Context)) throw new EducationException(EducationError.Conflict);
            if (row.Record == null ? input.Version.HasValue : input.Version != row.Record.Version)
                throw new EducationException(EducationError.Conflict);
            if (input.NotesSupplied) _ = EducationAccess.Text(input.Notes);
        }
        var now = education.Now;
        var session = board.Session;
        if (session == null)
        {
            session = new CircleSession
            {
                Id = Guid.NewGuid(), CircleId = circleId, CircleTeacherId = board.Assignment.Id,
                SessionDate = board.Date, StartTime = board.Start!.Value, EndTime = board.End!.Value,
                CreatedAt = now, CreatedByUserId = actor.UserId
            };
            records.Add(session);
            education.Append(actor.UserId, mosqueId, session.Id, "CircleSession", AuditAction.CircleSessionCreated,
                null, new SessionAudit(CircleId: session.CircleId, CircleTeacherId: session.CircleTeacherId,
                    SessionDate: session.SessionDate, StartTime: session.StartTime,
                    EndTime: session.EndTime), ip);
        }
        var existingIds = roster.Items.Where(r => r.Record != null).Select(r => r.Record!.Id).ToArray();
        var locked = (await records.LockRecordsAsync(existingIds, ct)).ToDictionary(r => r.Id);
        List<EducationNotificationEvent> events = [];
        foreach (var input in changes)
        {
            var row = rows[input.StudentId];
            var status = (AttendanceStatus)input.Status;
            var notes = input.NotesSupplied ? EducationAccess.Text(input.Notes) : row.Record?.Notes;
            if (row.Record == null)
            {
                var record = new AttendanceRecord
                {
                    Id = Guid.NewGuid(), CircleSessionId = session.Id, CircleId = circleId,
                    StudentEnrollmentId = row.Context.EnrollmentId, Status = status, Notes = notes,
                    CreatedAt = now, CreatedByUserId = actor.UserId
                };
                records.Add(record);
                education.Append(actor.UserId, mosqueId, record.Id, "AttendanceRecord", AuditAction.AttendanceCreated,
                    null, new AttendanceAudit(StudentId: input.StudentId,
                        StudentEnrollmentId: record.StudentEnrollmentId,
                        CircleSessionId: record.CircleSessionId, Status: (int)record.Status,
                        Notes: record.Notes), ip,
                    row.Context.StudentId, row.Context.StudentName);
                if (status != AttendanceStatus.Present) events.Add(new(input.StudentId, record.Id, NotificationType.AbsenceRecorded));
            }
            else
            {
                var record = locked.GetValueOrDefault(row.Record.Id) ?? throw new EducationException(EducationError.Missing);
                if (record.Version != input.Version || record.DeletedAt != null) throw new EducationException(EducationError.Conflict);
                if (record.Status == status && record.Notes == notes) continue;
                var before = new AttendanceAudit(Status: (int)record.Status, Notes: record.Notes);
                var changedStatus = record.Status != status;
                var type = record.Status == AttendanceStatus.Present ? NotificationType.AbsenceRecorded : NotificationType.AttendanceCorrected;
                record.Status = status; record.Notes = notes; record.UpdatedAt = now; record.UpdatedByUserId = actor.UserId;
                education.Append(actor.UserId, mosqueId, record.Id, "AttendanceRecord", AuditAction.AttendanceUpdated,
                    before, new AttendanceAudit(Status: (int)record.Status, Notes: record.Notes), ip,
                    row.Context.StudentId, row.Context.StudentName);
                if (changedStatus) events.Add(new(input.StudentId, record.Id, type));
            }
        }
        await notifications.StageAsync(mosqueId, events, ct);
        await work.SaveChangesAsync(ct);
        return true;
    }, ct);

    public Task DeleteAsync(Guid mosqueId, Guid circleId, Guid id, uint version, IPAddress? ip, CancellationToken ct) =>
        education.TransactionAsync(async () =>
        {
            if (version == 0) throw new EducationException(EducationError.InvalidInput);
            var actor = await education.LockActorAsync(ct);
            var entry = await records.GetAsync(actor, mosqueId, circleId, id, ct) ?? throw new EducationException(EducationError.Missing);
            if (actor.Role == "Teacher" && actor.UserId != entry.Context.TeacherUserId)
                throw new AccountException(AccountError.Forbidden);
            await education.LockContextAsync(actor, entry.Context, ct);
            var record = await records.LockRecordAsync(id, ct) ?? throw new EducationException(EducationError.Missing);
            entry = await records.GetAsync(actor, mosqueId, circleId, id, ct) ?? throw new EducationException(EducationError.Missing);
            if (record.DeletedAt != null) return false;
            var board = await access.ContextAsync(actor, mosqueId, circleId, entry.Session.SessionDate, ct);
            if (!access.CanWrite(actor, board, entry.Context)) throw new EducationException(EducationError.Conflict);
            if (record.Version != version) throw new EducationException(EducationError.Conflict);
            record.DeletedAt = education.Now; record.DeletedByUserId = actor.UserId;
            education.Append(actor.UserId, mosqueId, id, "AttendanceRecord", AuditAction.AttendanceDeleted,
                new AttendanceAudit(Status: (int)record.Status, Notes: record.Notes),
                new AttendanceAudit(DeletedAt: record.DeletedAt), ip,
                entry.Context.StudentId, entry.Context.StudentName);
            if (record.Status != AttendanceStatus.Present)
                await notifications.StageAsync(mosqueId, [new(entry.Context.StudentId, id, NotificationType.AttendanceCorrected)], ct);
            return true;
        }, ct);
}
