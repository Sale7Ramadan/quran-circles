using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Circles.Models;
using QuranCircles.Data.Features.Enrollments.Models;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.Enrollments;

internal sealed class EnrollmentRepository(QuranCirclesDbContext db) : IEnrollmentRepository
{
    private IQueryable<Mosque> Mosques(MosqueScope scope, Guid mosqueId) =>
        db.Mosques.Where(m => m.Id == mosqueId && (scope.IsSuperAdmin || (m.IsActive &&
            db.MosqueAdmins.Any(a => a.MosqueId == m.Id && a.UserId == scope.UserId && a.EndedAt == null))));

    private IQueryable<EnrollmentEntry> Entries =>
        from enrollment in db.StudentEnrollments.AsNoTracking()
        join membership in db.StudentMosques on enrollment.StudentMosqueId equals membership.Id
        join student in db.Students on membership.StudentId equals student.Id
        join circle in db.Circles on enrollment.CircleId equals circle.Id
        join mosque in db.Mosques on enrollment.MosqueId equals mosque.Id
        select new EnrollmentEntry
        {
            Enrollment = enrollment, StudentId = student.Id, StudentUserId = student.UserId,
            CircleName = circle.Name, IsCircleActive = circle.IsActive,
            MosqueName = mosque.Name, IsMosqueActive = mosque.IsActive
        };

    private IQueryable<EnrollmentEntry> Scoped(MosqueScope scope, Guid mosqueId) =>
        from mosque in Mosques(scope, mosqueId)
        join entry in Entries on mosque.Id equals entry.Enrollment.MosqueId
        select entry;

    private IQueryable<EnrollmentEntry> OwnCurrent(Guid userId) =>
        from entry in Entries
        join membership in db.StudentMosques on entry.Enrollment.StudentMosqueId equals membership.Id
        where entry.StudentUserId == userId && entry.Enrollment.EndedAt == null &&
            membership.EndedAt == null && membership.Status == StudentMembershipStatus.Active && entry.IsMosqueActive
        select entry;

    public Task<bool> HasStudentMembershipAsync(MosqueScope scope, Guid mosqueId, Guid studentId, CancellationToken ct) =>
        (from mosque in Mosques(scope, mosqueId)
         join membership in db.StudentMosques on mosque.Id equals membership.MosqueId
         where membership.StudentId == studentId
         select membership.Id).AnyAsync(ct);

    public Task<EnrollmentEntry?> GetAsync(MosqueScope scope, Guid mosqueId, Guid studentId, Guid id, CancellationToken ct) =>
        Scoped(scope, mosqueId).SingleOrDefaultAsync(e => e.StudentId == studentId && e.Enrollment.Id == id, ct);

    public Task<EnrollmentEntry?> CurrentAsync(MosqueScope scope, Guid mosqueId, Guid studentId, CancellationToken ct) =>
        (from entry in Scoped(scope, mosqueId)
         join membership in db.StudentMosques on entry.Enrollment.StudentMosqueId equals membership.Id
         where entry.StudentId == studentId && entry.Enrollment.EndedAt == null &&
             membership.EndedAt == null && membership.Status == StudentMembershipStatus.Active
         select entry).SingleOrDefaultAsync(ct);

    public Task<EnrollmentPage> HistoryAsync(MosqueScope scope, Guid mosqueId, Guid studentId,
        int page, int pageSize, CancellationToken ct) =>
        PageAsync(Scoped(scope, mosqueId).Where(e => e.StudentId == studentId), page, pageSize, ct);

    public async Task<StudentEnrollment?> OpenForStudentAsync(Guid studentId, CancellationToken ct)
    {
        var rows = await (from enrollment in db.StudentEnrollments.AsNoTracking()
                          join membership in db.StudentMosques on enrollment.StudentMosqueId equals membership.Id
                          where membership.StudentId == studentId && enrollment.EndedAt == null
                          select enrollment).Take(2).ToListAsync(ct);
        if (rows.Count > 1) throw new ConstraintConflictException();
        return rows.SingleOrDefault();
    }

    public Task<StudentEnrollment?> OpenForMembershipAsync(Guid membershipId, CancellationToken ct) =>
        db.StudentEnrollments.AsNoTracking().SingleOrDefaultAsync(e =>
            e.StudentMosqueId == membershipId && e.EndedAt == null, ct);

    public Task<EnrollmentEntry?> OwnCurrentAsync(Guid userId, CancellationToken ct) =>
        OwnCurrent(userId).SingleOrDefaultAsync(ct);

    public Task<EnrollmentPage> OwnHistoryAsync(Guid userId, int page, int pageSize, CancellationToken ct) =>
        PageAsync(Entries.Where(e => e.StudentUserId == userId), page, pageSize, ct);

    public Task<CircleTeacherEntry?> OwnTeacherAsync(Guid userId, Guid circleId, CancellationToken ct) =>
        (from entry in OwnCurrent(userId)
         join assignment in db.CircleTeachers.AsNoTracking() on entry.Enrollment.CircleId equals assignment.CircleId
         join membership in db.TeacherMosques on assignment.TeacherMosqueId equals membership.Id
         join teacher in db.Teachers on membership.TeacherId equals teacher.Id
         join user in db.Users on teacher.UserId equals user.Id
         where entry.Enrollment.CircleId == circleId && assignment.EndedAt == null && membership.EndedAt == null
         select new CircleTeacherEntry
         {
             Assignment = assignment, TeacherId = teacher.Id, FullName = teacher.FullName, IsAccountActive = user.IsActive
         }).SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<CircleSchedule>> OwnSchedulesAsync(Guid userId, Guid circleId, CancellationToken ct) =>
        await (from entry in OwnCurrent(userId)
               join schedule in db.CircleSchedules.AsNoTracking() on entry.Enrollment.CircleId equals schedule.CircleId
               where entry.Enrollment.CircleId == circleId && schedule.IsActive
               orderby schedule.DayOfWeek
               select schedule).ToListAsync(ct);

    private static async Task<EnrollmentPage> PageAsync(IQueryable<EnrollmentEntry> query,
        int page, int pageSize, CancellationToken ct)
    {
        int count = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(e => e.Enrollment.EnrolledAt).ThenBy(e => e.Enrollment.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new(rows, count);
    }

    public void Add(StudentEnrollment enrollment) => db.StudentEnrollments.Add(enrollment);

    public void End(StudentEnrollment enrollment, Guid actorId, DateTime endedAt)
    {
        db.StudentEnrollments.Attach(enrollment);
        enrollment.EndedAt = endedAt;
        enrollment.EndedByUserId = actorId;
    }
}
