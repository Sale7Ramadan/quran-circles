using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Attendance.Models;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Education;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Attendance;

internal sealed class AttendanceRepository(QuranCirclesDbContext db, EducationQueries education) : IAttendanceRepository
{
    private IQueryable<Guid> TeacherCircles(Guid userId, bool current) =>
        from a in db.CircleTeachers
        join m in db.TeacherMosques on a.TeacherMosqueId equals m.Id
        join t in db.Teachers on m.TeacherId equals t.Id
        where t.UserId == userId && (!current || (a.EndedAt == null && m.EndedAt == null))
        select a.CircleId;

    public Task<AttendanceCircleData?> CircleAsync(EducationReader reader, Guid mosqueId, Guid circleId, CancellationToken ct) =>
        (from c in db.Circles
         join m in db.Mosques on c.MosqueId equals m.Id
         where c.Id == circleId && m.Id == mosqueId &&
             (reader.Role == "SuperAdmin" ||
              (m.IsActive && reader.Role == "MosqueAdmin" && db.MosqueAdmins.Any(a => a.MosqueId == m.Id && a.UserId == reader.UserId && a.EndedAt == null)) ||
              (m.IsActive && reader.Role == "Teacher" && TeacherCircles(reader.UserId, false).Contains(c.Id)))
         select new AttendanceCircleData(c.Id, c.Name, c.IsActive, m.IsActive,
             reader.Role == "Teacher" && TeacherCircles(reader.UserId, true).Contains(c.Id))).SingleOrDefaultAsync(ct);

    public Task<CircleSession?> SessionAsync(Guid circleId, DateOnly date, CancellationToken ct) =>
        db.CircleSessions.AsNoTracking().SingleOrDefaultAsync(s => s.CircleId == circleId && s.SessionDate == date, ct);
    public Task<CircleSchedule?> ScheduleAsync(Guid circleId, short day, CancellationToken ct) =>
        db.CircleSchedules.AsNoTracking().SingleOrDefaultAsync(s => s.CircleId == circleId && s.DayOfWeek == day && s.IsActive, ct);
    public Task<AttendanceAssignmentData?> AssignmentAsync(Guid circleId, Guid? assignmentId, DateTime instant, CancellationToken ct) =>
        (from a in db.CircleTeachers
         join m in db.TeacherMosques on a.TeacherMosqueId equals m.Id
         join t in db.Teachers on m.TeacherId equals t.Id
         join u in db.Users on t.UserId equals u.Id
         where a.CircleId == circleId && (assignmentId.HasValue ? a.Id == assignmentId.Value :
             a.AssignedAt <= instant && (a.EndedAt == null || a.EndedAt > instant))
         select new AttendanceAssignmentData(a.Id, t.UserId, t.FullName, a.AssignedAt, a.EndedAt, m.JoinedAt, m.EndedAt, u.IsActive,
             db.UserRoles.Any(l => l.UserId == u.Id && db.Roles.Any(r => r.Id == l.RoleId && r.Name == "Teacher")))).SingleOrDefaultAsync(ct);

    public async Task<AttendancePage<AttendanceRosterEntry>> RosterAsync(EducationReader reader, Guid circleId, Guid assignmentId,
        DateTime instant, Guid? sessionId, IReadOnlyCollection<Guid>? students, int page, int size, CancellationToken ct)
    {
        var contexts = education.VisibleContexts(reader).Where(c => c.CircleId == circleId && c.AssignmentId == assignmentId &&
            c.EnrolledAt <= instant && (c.EnrollmentEndedAt == null || c.EnrollmentEndedAt > instant) &&
            c.StudentJoinedAt <= instant && (c.MembershipEndedAt == null || c.MembershipEndedAt > instant));
        if (students != null) contexts = contexts.Where(c => students.Contains(c.StudentId));
        var query = from c in contexts
                    join r in db.AttendanceRecords.AsNoTracking().Where(r => r.CircleSessionId == sessionId && r.DeletedAt == null)
                        on c.EnrollmentId equals r.StudentEnrollmentId into records
                    from r in records.DefaultIfEmpty()
                    select new AttendanceRosterEntry { Context = c, Record = r };
        var count = await query.CountAsync(ct);
        var rows = await query.OrderBy(r => r.Context.StudentName).ThenBy(r => r.Context.EnrollmentId)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new(rows, count);
    }

    private IQueryable<AttendanceEntry> Visible(EducationReader reader) =>
        from r in db.AttendanceRecords.AsNoTracking()
        join s in db.CircleSessions on r.CircleSessionId equals s.Id
        join c in education.VisibleContexts(reader) on new { EnrollmentId = r.StudentEnrollmentId, AssignmentId = s.CircleTeacherId }
            equals new { c.EnrollmentId, c.AssignmentId }
        select new AttendanceEntry { Record = r, Session = s, Context = c };

    private IQueryable<AttendanceEntry> Filter(EducationReader reader, AttendanceFilter filter)
    {
        var query = Visible(reader).Where(e => e.Record.DeletedAt == null);
        if (filter.FromDate.HasValue) query = query.Where(e => e.Session.SessionDate >= filter.FromDate.Value);
        if (filter.ToDate.HasValue) query = query.Where(e => e.Session.SessionDate < filter.ToDate.Value);
        if (filter.Status.HasValue) query = query.Where(e => e.Record.Status == filter.Status.Value);
        return query;
    }

    public async Task<AttendanceCounts> CountsAsync(EducationReader reader, Guid? mosqueId, Guid? circleId, Guid? studentId, AttendanceFilter filter, CancellationToken ct)
    {
        var query = Filter(reader, filter);
        if (mosqueId.HasValue) query = query.Where(e => e.Context.MosqueId == mosqueId.Value);
        if (circleId.HasValue) query = query.Where(e => e.Context.CircleId == circleId.Value);
        if (studentId.HasValue) query = query.Where(e => e.Context.StudentId == studentId.Value);
        var counts = await query.GroupBy(e => e.Record.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync(ct);
        int Count(AttendanceStatus status) => counts.Where(c => c.Status == status).Select(c => c.Count).SingleOrDefault();
        return new(Count(AttendanceStatus.Present), Count(AttendanceStatus.Absent), Count(AttendanceStatus.Excused));
    }

    public async Task<AttendancePage<CircleSession>> SessionsAsync(EducationReader reader, AttendanceCircleData circle, AttendanceFilter filter, CancellationToken ct)
    {
        var query = db.CircleSessions.AsNoTracking().Where(s => s.CircleId == circle.Id);
        if (reader.Role == "Teacher" && !circle.ReaderIsCurrentTeacher)
            query = query.Where(s => db.CircleTeachers.Any(a => a.Id == s.CircleTeacherId &&
                db.TeacherMosques.Any(m => m.Id == a.TeacherMosqueId && db.Teachers.Any(t => t.Id == m.TeacherId && t.UserId == reader.UserId))));
        if (filter.FromDate.HasValue) query = query.Where(s => s.SessionDate >= filter.FromDate);
        if (filter.ToDate.HasValue) query = query.Where(s => s.SessionDate < filter.ToDate);
        var count = await query.CountAsync(ct);
        return new(await query.OrderByDescending(s => s.SessionDate).ThenBy(s => s.Id)
            .Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToListAsync(ct), count);
    }

    public async Task<AttendancePage<AttendanceEntry>> StudentRecordsAsync(EducationReader reader, Guid studentId, AttendanceFilter filter, CancellationToken ct)
    {
        var query = Filter(reader, filter).Where(e => e.Context.StudentId == studentId);
        int count = await query.CountAsync(ct);
        return new(await query.OrderByDescending(e => e.Session.SessionDate).ThenBy(e => e.Record.Id)
            .Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToListAsync(ct), count);
    }
    public Task<Guid?> OwnStudentIdAsync(Guid userId, CancellationToken ct) =>
        db.Students.Where(s => s.UserId == userId).Select(s => (Guid?)s.Id).SingleOrDefaultAsync(ct);
    public Task<AttendanceEntry?> GetAsync(EducationReader reader, Guid mosqueId, Guid circleId, Guid id, CancellationToken ct) =>
        Visible(reader).SingleOrDefaultAsync(e => e.Record.Id == id && e.Context.MosqueId == mosqueId && e.Context.CircleId == circleId, ct);

    public async Task LockCircleAsync(Guid mosqueId, Guid circleId, CancellationToken ct)
    {
        await db.Database.ExecuteSqlAsync($"""SELECT "Id" FROM "Mosques" WHERE "Id" = {mosqueId} FOR UPDATE""", ct);
        await db.Database.ExecuteSqlAsync($"""SELECT "Id" FROM "Circles" WHERE "Id" = {circleId} AND "MosqueId" = {mosqueId} FOR UPDATE""", ct);
    }
    public async Task<AttendanceRecord?> LockRecordAsync(Guid id, CancellationToken ct) =>
        (await db.AttendanceRecords.FromSql($"""SELECT r.*, r.xmin FROM "AttendanceRecords" r WHERE r."Id" = {id} FOR UPDATE OF r""").ToListAsync(ct)).SingleOrDefault();
    public async Task<IReadOnlyList<AttendanceRecord>> LockRecordsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return [];
        return await db.AttendanceRecords.FromSql($"""
            SELECT r.*, r.xmin FROM "AttendanceRecords" r
            WHERE r."Id" = ANY({ids.ToArray()}) ORDER BY r."Id" FOR UPDATE OF r
            """).ToListAsync(ct);
    }
    public void Add(CircleSession session) => db.CircleSessions.Add(session);
    public void Add(AttendanceRecord record) => db.AttendanceRecords.Add(record);
}
