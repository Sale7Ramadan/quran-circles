using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Persistence;
using QuranCircles.Data.Features.Mosques.Models;
using QuranCircles.Data.Features.Students.Models;

namespace QuranCircles.Data.Features.Students;

internal sealed class StudentRepository(QuranCirclesDbContext db) : IStudentRepository
{
    private IQueryable<StudentAccount> Accounts =>
        from student in db.Students
        join user in db.Users on student.UserId equals user.Id
        join link in db.UserRoles on user.Id equals link.UserId
        join role in db.Roles on link.RoleId equals role.Id
        join level in db.EducationLevels on student.EducationLevelId equals level.Id
        where role.Name == "Student"
        select new StudentAccount
        {
            Id = student.Id, UserId = user.Id, UserName = user.UserName!, FullName = student.FullName,
            FatherName = student.FatherName, MotherName = student.MotherName, Gender = student.Gender,
            BirthYear = student.BirthYear, Country = student.Country, Governorate = student.Governorate,
            EducationLevelId = level.Id,
            EducationLevelName = level.Name, IsEducationLevelActive = level.IsActive,
            PhoneNumber = user.PhoneNumber, IsActive = user.IsActive, CreatedAt = student.CreatedAt,
            UpdatedAt = user.UpdatedAt ?? student.UpdatedAt, Version = user.ConcurrencyStamp
        };

    private IQueryable<StudentMosqueMembership> Memberships(MosqueScope scope, Guid mosqueId) =>
        db.StudentMosques.AsNoTracking().Where(m => m.MosqueId == mosqueId &&
            db.Mosques.Any(mosque => mosque.Id == m.MosqueId && (scope.IsSuperAdmin ||
                (mosque.IsActive && db.MosqueAdmins.Any(a => a.UserId == scope.UserId &&
                    a.MosqueId == mosque.Id && a.EndedAt == null)))));

    private IQueryable<StudentEntry> Entries(IQueryable<StudentMosqueMembership> memberships) =>
        from membership in memberships
        join account in Accounts on membership.StudentId equals account.Id
        select new StudentEntry
        {
            Account = account, MembershipId = membership.Id, MosqueId = membership.MosqueId,
            Status = membership.Status, JoinedAt = membership.JoinedAt, EndedAt = membership.EndedAt
        };

    private IQueryable<StudentEntry> Visible(MosqueScope scope, Guid mosqueId) =>
        Entries(Memberships(scope, mosqueId).Where(m =>
            m.Id == db.StudentMosques.Where(other => other.StudentId == m.StudentId && other.MosqueId == mosqueId)
                .OrderByDescending(other => other.JoinedAt).ThenByDescending(other => other.Id).Select(other => other.Id).First()
            && (scope.IsSuperAdmin || !db.StudentMosques.Any(other => other.StudentId == m.StudentId &&
                other.MosqueId != mosqueId && other.EndedAt == null))));

    public async Task<StudentPage> ListAsync(MosqueScope scope, Guid mosqueId, int page, int pageSize,
        string? search, bool? isActive, StudentGender? gender, int? educationLevelId, Guid? circleId, Guid? levelId,
        StudentMembershipStatus? status, string? country, bool unenrolledOnly, string sortBy, bool descending, CancellationToken ct)
    {
        var query = Visible(scope, mosqueId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim();
            query = query.Where(s => s.Account.FullName.Contains(value));
        }
        if (isActive.HasValue) query = query.Where(s => s.Account.IsActive == isActive.Value);
        if (gender.HasValue) query = query.Where(s => s.Account.Gender == gender.Value);
        if (educationLevelId.HasValue) query = query.Where(s => s.Account.EducationLevelId == educationLevelId.Value);
        if (status.HasValue) query = query.Where(s => s.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(country)) query = query.Where(s => s.Account.Country == country.Trim());
        if (unenrolledOnly)
            query = query.Where(s => !db.StudentEnrollments.Any(e =>
                e.StudentMosqueId == s.MembershipId && e.EndedAt == null));
        if (circleId.HasValue || levelId.HasValue)
            query = query.Where(s => db.StudentEnrollments.Any(e =>
                e.StudentMosqueId == s.MembershipId && e.EndedAt == null &&
                (!circleId.HasValue || e.CircleId == circleId.Value) &&
                (!levelId.HasValue || db.Circles.Any(c => c.Id == e.CircleId && c.LevelId == levelId.Value))));
        int total = await query.CountAsync(ct);
        IOrderedQueryable<StudentEntry> ordered = (sortBy, descending) switch
        {
            ("fullName", false) => query.OrderBy(s => s.Account.FullName),
            ("fullName", true) => query.OrderByDescending(s => s.Account.FullName),
            ("createdAt", false) => query.OrderBy(s => s.Account.CreatedAt),
            _ => query.OrderByDescending(s => s.Account.CreatedAt)
        };
        var items = await ordered.ThenBy(s => s.Account.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new StudentPage(items, total);
    }

    public Task<StudentEntry?> GetAsync(MosqueScope scope, Guid mosqueId, Guid studentId, CancellationToken ct) =>
        Visible(scope, mosqueId).SingleOrDefaultAsync(s => s.Account.Id == studentId, ct);

    public Task<StudentEntry?> GetOwnAsync(Guid userId, CancellationToken ct) =>
        Entries(db.StudentMosques.AsNoTracking().Where(m => db.Students.Any(s => s.Id == m.StudentId && s.UserId == userId))
            .OrderByDescending(m => m.JoinedAt).ThenByDescending(m => m.Id).Take(1)).SingleOrDefaultAsync(ct);

    public async Task<Student?> LockAsync(Guid studentId, CancellationToken ct) =>
        (await db.Students.FromSql($"""
            SELECT s.*, s.xmin FROM "Students" s WHERE s."Id" = {studentId} FOR UPDATE OF s
            """).ToListAsync(ct)).SingleOrDefault();

    public Task<StudentMembershipRecord?> GetMembershipAsync(MosqueScope scope, Guid mosqueId, Guid studentId,
        Guid membershipId, CancellationToken ct) =>
        (from membership in Memberships(scope, mosqueId)
         join student in db.Students on membership.StudentId equals student.Id
         where student.Id == studentId && membership.Id == membershipId
         select new StudentMembershipRecord(membership, student.UserId)).SingleOrDefaultAsync(ct);

    public Task<bool> HasActiveMembershipAsync(Guid studentId, CancellationToken ct) =>
        db.StudentMosques.AnyAsync(m => m.StudentId == studentId && m.EndedAt == null, ct);

    public Task<Guid?> LatestMembershipIdAsync(Guid studentId, CancellationToken ct) =>
        db.StudentMosques.Where(m => m.StudentId == studentId).OrderByDescending(m => m.JoinedAt)
            .ThenByDescending(m => m.Id).Select(m => (Guid?)m.Id).FirstOrDefaultAsync(ct);

    public Task<Guid?> ManagedAccountMosqueAsync(Guid actorId, Guid userId, CancellationToken ct) =>
        (from student in db.Students
         join link in db.UserRoles on student.UserId equals link.UserId
         join role in db.Roles on link.RoleId equals role.Id
         join membership in db.StudentMosques on student.Id equals membership.StudentId
         join mosque in db.Mosques on membership.MosqueId equals mosque.Id
         where student.UserId == userId && role.Name == "Student" && membership.EndedAt == null &&
             mosque.IsActive && db.MosqueAdmins.Any(a => a.UserId == actorId &&
                 a.MosqueId == mosque.Id && a.EndedAt == null)
         select (Guid?)mosque.Id).SingleOrDefaultAsync(ct);

    public void Add(Student student) => db.Students.Add(student);
    public void AddMembership(StudentMosqueMembership membership) => db.StudentMosques.Add(membership);

    public void EndMembership(StudentMosqueMembership membership, DateTime endedAt)
    {
        db.StudentMosques.Attach(membership);
        membership.Status = StudentMembershipStatus.Ended;
        membership.EndedAt = endedAt;
    }
}
