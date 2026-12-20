using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Enrollments.Models;
using QuranCircles.Data.Features.Mosques.Models;

namespace QuranCircles.Data.Features.Enrollments;

internal sealed class CircleReadRepository(QuranCirclesDbContext db) : ICircleReadRepository
{
    private IQueryable<Mosque> Mosques(MosqueScope scope, Guid mosqueId) =>
        db.Mosques.Where(m => m.Id == mosqueId && (scope.IsSuperAdmin || (m.IsActive &&
            db.MosqueAdmins.Any(a => a.MosqueId == m.Id && a.UserId == scope.UserId && a.EndedAt == null))));

    private IQueryable<Circle> Circles(MosqueScope scope, Guid mosqueId, Guid circleId) =>
        from mosque in Mosques(scope, mosqueId)
        join circle in db.Circles on mosque.Id equals circle.MosqueId
        where circle.Id == circleId
        select circle;

    private IQueryable<TeacherCircleEntry> Assignments =>
        from assignment in db.CircleTeachers.AsNoTracking()
        join membership in db.TeacherMosques on assignment.TeacherMosqueId equals membership.Id
        join teacher in db.Teachers on membership.TeacherId equals teacher.Id
        join circle in db.Circles on assignment.CircleId equals circle.Id
        join mosque in db.Mosques on assignment.MosqueId equals mosque.Id
        select new TeacherCircleEntry
        {
            AssignmentId = assignment.Id, TeacherId = teacher.Id, TeacherUserId = teacher.UserId,
            MembershipId = membership.Id, MembershipEndedAt = membership.EndedAt,
            CircleId = circle.Id, CircleName = circle.Name, Gender = (short)circle.Gender,
            LevelId = circle.LevelId, IsCircleActive = circle.IsActive,
            MosqueId = mosque.Id, MosqueName = mosque.Name, IsMosqueActive = mosque.IsActive,
            AssignedAt = assignment.AssignedAt, EndedAt = assignment.EndedAt
        };

    private IQueryable<TeacherCircleEntry> OwnCurrent(Guid userId) =>
        Assignments.Where(a => a.TeacherUserId == userId && a.EndedAt == null &&
            a.MembershipEndedAt == null && a.IsMosqueActive);

    private IQueryable<Circle> OwnCircles(Guid userId, Guid circleId)
    {
        var ids = OwnCurrent(userId).Where(a => a.CircleId == circleId).Select(a => a.CircleId);
        return db.Circles.Where(c => ids.Contains(c.Id));
    }

    public Task<bool> HasTeacherMembershipAsync(MosqueScope scope, Guid mosqueId, Guid teacherId, CancellationToken ct) =>
        (from mosque in Mosques(scope, mosqueId)
         join membership in db.TeacherMosques on mosque.Id equals membership.MosqueId
         where membership.TeacherId == teacherId
         select membership.Id).AnyAsync(ct);

    public Task<TeacherCirclePage> TeacherCirclesAsync(MosqueScope scope, Guid mosqueId, Guid teacherId,
        bool history, int page, int pageSize, CancellationToken ct)
    {
        var query = from mosque in Mosques(scope, mosqueId)
                    join assignment in Assignments on mosque.Id equals assignment.MosqueId
                    where assignment.TeacherId == teacherId
                    select assignment;
        if (!history) query = query.Where(a => a.EndedAt == null && a.MembershipEndedAt == null);
        return AssignmentPageAsync(query, page, pageSize, ct);
    }

    public Task<TeacherCirclePage> OwnCirclesAsync(Guid userId, bool history, int page, int pageSize, CancellationToken ct) =>
        AssignmentPageAsync(history ? Assignments.Where(a => a.TeacherUserId == userId) : OwnCurrent(userId),
            page, pageSize, ct);

    public async Task<TeacherSchedulePage> OwnSchedulesAsync(Guid userId, int page, int pageSize, CancellationToken ct)
    {
        var query = from assignment in OwnCurrent(userId)
                    join schedule in db.CircleSchedules on assignment.CircleId equals schedule.CircleId
                    where schedule.IsActive
                    select new TeacherScheduleEntry
                    {
                        CircleId = assignment.CircleId, CircleName = assignment.CircleName,
                        MosqueId = assignment.MosqueId, MosqueName = assignment.MosqueName,
                        IsCircleActive = assignment.IsCircleActive,
                        DayOfWeek = schedule.DayOfWeek, StartTime = schedule.StartTime, EndTime = schedule.EndTime
                    };
        int count = await query.CountAsync(ct);
        var rows = await query.OrderBy(s => s.MosqueId).ThenBy(s => s.CircleId).ThenBy(s => s.DayOfWeek)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new(rows, count);
    }

    public Task<bool> CanReadOwnCircleAsync(Guid userId, Guid circleId, CancellationToken ct) =>
        OwnCurrent(userId).AnyAsync(a => a.CircleId == circleId, ct);

    public Task<EnrollmentRosterPage> OwnRosterAsync(Guid userId, Guid circleId, int page,
        int pageSize, string? search, CancellationToken ct) =>
        RosterPageAsync(Roster(OwnCircles(userId, circleId)), page, pageSize, search, ct);

    public Task<EnrollmentRosterPage> RosterAsync(MosqueScope scope, Guid mosqueId, Guid circleId,
        int page, int pageSize, string? search, CancellationToken ct) =>
        RosterPageAsync(Roster(Circles(scope, mosqueId, circleId)), page, pageSize, search, ct);

    private IQueryable<EnrollmentRosterItem> Roster(IQueryable<Circle> circles) =>
        from circle in circles
        join enrollment in db.StudentEnrollments on circle.Id equals enrollment.CircleId
        join membership in db.StudentMosques on enrollment.StudentMosqueId equals membership.Id
        join student in db.Students on membership.StudentId equals student.Id
        join user in db.Users on student.UserId equals user.Id
        join roleLink in db.UserRoles on user.Id equals roleLink.UserId
        join role in db.Roles on roleLink.RoleId equals role.Id
        join education in db.EducationLevels on student.EducationLevelId equals education.Id
        where enrollment.EndedAt == null && membership.EndedAt == null &&
            membership.Status == StudentMembershipStatus.Active && role.Name == "Student"
        select new EnrollmentRosterItem
        {
            StudentId = student.Id, MembershipId = membership.Id, EnrollmentId = enrollment.Id,
            FullName = student.FullName, Gender = (short)student.Gender, BirthYear = student.BirthYear,
            EducationLevelName = education.Name, IsAccountActive = user.IsActive, EnrolledAt = enrollment.EnrolledAt
        };

    public async Task<EnrollmentCounts> CountsAsync(MosqueScope scope, Guid mosqueId, Guid circleId, CancellationToken ct)
    {
        var rows = from circle in Circles(scope, mosqueId, circleId)
                   join enrollment in db.StudentEnrollments on circle.Id equals enrollment.CircleId
                   select new { enrollment.EndedAt };
        return await rows.GroupBy(_ => 1).Select(g => new EnrollmentCounts(
            g.Count(e => e.EndedAt == null), g.Count(e => e.EndedAt != null)))
            .SingleOrDefaultAsync(ct) ?? new EnrollmentCounts(0, 0);
    }

    private static async Task<EnrollmentRosterPage> RosterPageAsync(IQueryable<EnrollmentRosterItem> query,
        int page, int pageSize, string? search, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s => s.FullName.Contains(term));
        }
        int count = await query.CountAsync(ct);
        var rows = await query.OrderBy(s => s.FullName).ThenBy(s => s.StudentId)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new(rows, count);
    }

    private static async Task<TeacherCirclePage> AssignmentPageAsync(IQueryable<TeacherCircleEntry> query,
        int page, int pageSize, CancellationToken ct)
    {
        int count = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(a => a.AssignedAt).ThenBy(a => a.AssignmentId)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new(rows, count);
    }
}
