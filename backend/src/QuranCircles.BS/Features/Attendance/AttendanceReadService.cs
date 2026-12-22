using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Attendance;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Guardians;

namespace QuranCircles.BS.Features.Attendance;

public sealed class AttendanceReadService(IAttendanceRepository records, AttendanceAccess access,
    AttendanceTime time, EducationAccess education, IGuardianRepository guardians)
{
    public async Task<AttendanceBoard> BoardAsync(Guid mosqueId, Guid circleId, string? date, int page, int size, CancellationToken ct)
    {
        access.Filter(page, size, null, null, null);
        var actor = education.Reader("SuperAdmin", "MosqueAdmin", "Teacher");
        var board = await access.ContextAsync(actor, mosqueId, circleId, time.Date(date), ct);
        var rows = board.Instant.HasValue && board.Assignment != null
            ? await records.RosterAsync(actor, circleId, board.Assignment.Id, board.Instant.Value, board.Session?.Id, null, page, size, ct)
            : new Data.Features.Attendance.Models.AttendancePage<Data.Features.Attendance.Models.AttendanceRosterEntry>([], 0);
        var canWrite = access.CanWrite(actor, board);
        return new(circleId, board.Circle.Name, board.Date, time.ZoneId,
            board.Session == null ? null : AttendanceMapping.Session(board.Session),
            board.Assignment?.TeacherName, board.Assignment?.Id, board.Start, board.End, canWrite,
            canWrite ? null : AttendanceAccess.BlockedReason,
            AttendanceMapping.Page(rows.Items.Select(r => new AttendanceRow(r.Context.StudentId, r.Context.StudentName,
                r.Context.EnrollmentId, r.Record?.Id, r.Record == null ? null : (short)r.Record.Status,
                r.Record?.Notes, r.Record?.Version, EducationAccess.IsClosed(r.Context), access.CanWrite(actor, board, r.Context))).ToArray(),
                rows.TotalCount, page, size));
    }
    public async Task<AttendancePageResponse<AttendanceSessionDetails>> SessionsAsync(Guid mosqueId, Guid circleId,
        int page, int size, string? from, string? to, CancellationToken ct)
    {
        var actor = education.Reader("SuperAdmin", "MosqueAdmin", "Teacher");
        var filter = access.Filter(page, size, from, to, null);
        var circle = await records.CircleAsync(actor, mosqueId, circleId, ct) ?? throw new EducationException(EducationError.Missing);
        var result = await records.SessionsAsync(actor, circle, filter, ct);
        return AttendanceMapping.Page(result.Items.Select(AttendanceMapping.Session).ToArray(), result.TotalCount, page, size);
    }
    public async Task<AttendanceSummary> SummaryAsync(Guid mosqueId, Guid circleId, string? from, string? to, CancellationToken ct)
    {
        var actor = education.Reader("SuperAdmin", "MosqueAdmin", "Teacher");
        var filter = access.Filter(1, 30, from, to, null);
        _ = await records.CircleAsync(actor, mosqueId, circleId, ct) ?? throw new EducationException(EducationError.Missing);
        return AttendanceMapping.Summary(await records.CountsAsync(actor, mosqueId, circleId, null, filter, ct));
    }
    private async Task<(EducationReader Actor, Guid StudentId)> SelfAsync(Guid? childId, CancellationToken ct)
    {
        var actor = childId.HasValue ? education.Reader("Guardian") : education.Reader("Student");
        var id = childId ?? await records.OwnStudentIdAsync(actor.UserId, ct) ?? throw new EducationException(EducationError.Missing);
        if (childId.HasValue && await guardians.OwnChildAsync(actor.UserId, id, ct) == null)
            throw new EducationException(EducationError.Missing);
        return (actor, id);
    }
    public async Task<AttendancePageResponse<AttendanceRecordDetails>> SelfListAsync(Guid? childId,
        int page, int size, string? from, string? to, short? status, CancellationToken ct)
    {
        var (actor, id) = await SelfAsync(childId, ct);
        var filter = access.Filter(page, size, from, to, status);
        var result = await records.StudentRecordsAsync(actor, id, filter, ct);
        return AttendanceMapping.Page(result.Items.Select(AttendanceMapping.Record).ToArray(), result.TotalCount, page, size);
    }
    public async Task<AttendanceSummary> SelfSummaryAsync(Guid? childId, string? from, string? to, short? status, CancellationToken ct)
    {
        var (actor, id) = await SelfAsync(childId, ct);
        var filter = access.Filter(1, 30, from, to, status);
        return AttendanceMapping.Summary(await records.CountsAsync(actor, null, null, id, filter, ct));
    }
}
