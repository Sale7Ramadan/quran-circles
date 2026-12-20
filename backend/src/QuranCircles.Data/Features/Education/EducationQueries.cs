using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Education;

internal sealed class EducationQueries(QuranCirclesDbContext db)
{
    public IQueryable<EducationContextData> Contexts =>
        from enrollment in db.StudentEnrollments.AsNoTracking()
        join membership in db.StudentMosques on enrollment.StudentMosqueId equals membership.Id
        join student in db.Students on membership.StudentId equals student.Id
        join studentUser in db.Users on student.UserId equals studentUser.Id
        join circle in db.Circles on enrollment.CircleId equals circle.Id
        join mosque in db.Mosques on enrollment.MosqueId equals mosque.Id
        join assignment in db.CircleTeachers on circle.Id equals assignment.CircleId
        join teacherMembership in db.TeacherMosques on assignment.TeacherMosqueId equals teacherMembership.Id
        join teacher in db.Teachers on teacherMembership.TeacherId equals teacher.Id
        join teacherUser in db.Users on teacher.UserId equals teacherUser.Id
        select new EducationContextData
        {
            StudentId = student.Id, StudentUserId = student.UserId, StudentName = student.FullName,
            IsStudentActive = studentUser.IsActive,
            IsStudentRole = db.UserRoles.Any(l => l.UserId == student.UserId && db.Roles.Any(r => r.Id == l.RoleId && r.Name == "Student")),
            MembershipId = membership.Id, MembershipStatus = (short)membership.Status,
            StudentJoinedAt = membership.JoinedAt, MembershipEndedAt = membership.EndedAt,
            EnrollmentId = enrollment.Id, EnrolledAt = enrollment.EnrolledAt, EnrollmentEndedAt = enrollment.EndedAt,
            MosqueId = mosque.Id, IsMosqueActive = mosque.IsActive, CircleId = circle.Id,
            CircleName = circle.Name, IsCircleActive = circle.IsActive,
            AssignmentId = assignment.Id, AssignedAt = assignment.AssignedAt, AssignmentEndedAt = assignment.EndedAt,
            TeacherJoinedAt = teacherMembership.JoinedAt, TeacherMembershipEndedAt = teacherMembership.EndedAt,
            TeacherId = teacher.Id, TeacherUserId = teacher.UserId, TeacherName = teacher.FullName,
            IsTeacherActive = teacherUser.IsActive,
            IsTeacherRole = db.UserRoles.Any(l => l.UserId == teacher.UserId && db.Roles.Any(r => r.Id == l.RoleId && r.Name == "Teacher"))
        };

    private IQueryable<Guid> OwnCircles(Guid userId) =>
        from assignment in db.CircleTeachers
        join membership in db.TeacherMosques on assignment.TeacherMosqueId equals membership.Id
        join teacher in db.Teachers on membership.TeacherId equals teacher.Id
        where teacher.UserId == userId && assignment.EndedAt == null && membership.EndedAt == null
        select assignment.CircleId;

    private IQueryable<StudentMosqueMembership> CurrentStudents(Guid userId) =>
        from enrollment in db.StudentEnrollments
        join membership in db.StudentMosques on enrollment.StudentMosqueId equals membership.Id
        where membership.EndedAt == null &&
            membership.Status == StudentMembershipStatus.Active && enrollment.EndedAt == null &&
            OwnCircles(userId).Contains(enrollment.CircleId)
        select membership;

    public IQueryable<EducationContextData> VisibleContexts(EducationReader reader) => reader.Role switch
    {
        "SuperAdmin" => Contexts,
        "MosqueAdmin" => Contexts.Where(e => e.IsMosqueActive && db.MosqueAdmins.Any(a =>
            a.UserId == reader.UserId && a.MosqueId == e.MosqueId && a.EndedAt == null)),
        "Teacher" => Contexts.Where(e => e.IsMosqueActive &&
            (e.TeacherUserId == reader.UserId || OwnCircles(reader.UserId).Contains(e.CircleId) ||
                CurrentStudents(reader.UserId).Any(s => s.MosqueId == e.MosqueId && s.StudentId == e.StudentId))),
        "Student" => Contexts.Where(e => e.IsMosqueActive && e.StudentUserId == reader.UserId),
        "Guardian" => Contexts.Where(e => e.IsMosqueActive && db.StudentGuardians.Any(l =>
            l.StudentId == e.StudentId && l.EndedAt == null &&
            db.Guardians.Any(g => g.Id == l.GuardianId && g.UserId == reader.UserId))),
        _ => Contexts.Where(_ => false)
    };

    public async Task<bool> HasCurrentReadContextAsync(EducationReader reader, Guid mosqueId, Guid studentId, CancellationToken ct)
    {
        if (reader.Role == "Teacher")
            return await db.Mosques.AnyAsync(m => m.Id == mosqueId && m.IsActive &&
                    CurrentStudents(reader.UserId).Any(s => s.MosqueId == mosqueId && s.StudentId == studentId), ct);
        if (reader.Role is not ("SuperAdmin" or "MosqueAdmin")) return false;
        return await db.StudentMosques.AnyAsync(s => s.StudentId == studentId && s.MosqueId == mosqueId &&
            db.Mosques.Any(m => m.Id == mosqueId && (reader.Role == "SuperAdmin" ||
                (m.IsActive && db.MosqueAdmins.Any(a => a.UserId == reader.UserId &&
                    a.MosqueId == m.Id && a.EndedAt == null)))), ct);
    }

}
