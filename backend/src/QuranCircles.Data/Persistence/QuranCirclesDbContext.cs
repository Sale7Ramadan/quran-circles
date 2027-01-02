using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Attendance;
using QuranCircles.Data.Features.TeacherAttendance;
using QuranCircles.Data.Features.CircleLevels;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.EducationLevels;
using QuranCircles.Data.Features.Enrollments;
using QuranCircles.Data.Features.Examinations;
using QuranCircles.Data.Features.Guardians;
using QuranCircles.Data.Features.Homeworks;
using QuranCircles.Data.Features.MosqueAdmins;
using QuranCircles.Data.Features.Library;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Notifications;
using QuranCircles.Data.Features.Recitations;
using QuranCircles.Data.Features.Revisions;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Features.Teachers;
using QuranCircles.Data.Identity;
using QuranCircles.Data.Persistence.Configurations;

namespace QuranCircles.Data.Persistence;

public sealed class QuranCirclesDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public QuranCirclesDbContext(DbContextOptions<QuranCirclesDbContext> options)
        : base(options)
    {
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        await AuditSnapshots.CompleteAsync(this, ct);
        return await base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
    }

    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<EducationalAttachment> EducationalAttachments => Set<EducationalAttachment>();
    public DbSet<EducationalCategory> EducationalCategories => Set<EducationalCategory>();
    public DbSet<EducationalContent> EducationalContents => Set<EducationalContent>();
    public DbSet<EducationalSection> EducationalSections => Set<EducationalSection>();
    public DbSet<CircleLevel> CircleLevels => Set<CircleLevel>();
    public DbSet<Circle> Circles => Set<Circle>();
    public DbSet<CircleTeacherAssignment> CircleTeachers => Set<CircleTeacherAssignment>();
    public DbSet<CircleSuspensionPeriod> CircleSuspensionPeriods => Set<CircleSuspensionPeriod>();
    public DbSet<CircleSchedule> CircleSchedules => Set<CircleSchedule>();
    public DbSet<StudentEnrollment> StudentEnrollments => Set<StudentEnrollment>();
    public DbSet<EducationLevel> EducationLevels => Set<EducationLevel>();
    public DbSet<Mosque> Mosques => Set<Mosque>();
    public DbSet<MosqueAdminAssignment> MosqueAdmins => Set<MosqueAdminAssignment>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<TeacherMosqueMembership> TeacherMosques => Set<TeacherMosqueMembership>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentMosqueMembership> StudentMosques => Set<StudentMosqueMembership>();
    public DbSet<Guardian> Guardians => Set<Guardian>();
    public DbSet<StudentGuardianLink> StudentGuardians => Set<StudentGuardianLink>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<UserDevice> UserDevices => Set<UserDevice>();
    public DbSet<NotificationOutbox> NotificationOutbox => Set<NotificationOutbox>();
    public DbSet<RecitationRecord> RecitationRecords => Set<RecitationRecord>();
    public DbSet<RevisionRecord> RevisionRecords => Set<RevisionRecord>();
    public DbSet<HomeworkRecord> HomeworkRecords => Set<HomeworkRecord>();
    public DbSet<CircleSession> CircleSessions => Set<CircleSession>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<TeacherCheckIn> TeacherCheckIns => Set<TeacherCheckIn>();
    public DbSet<Examination> Examinations => Set<Examination>();
    public DbSet<ExaminationQuestion> ExaminationQuestions => Set<ExaminationQuestion>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(user =>
        {
            user.Property(x => x.UserName).IsRequired();
            user.Property(x => x.NormalizedUserName).IsRequired();
            user.Property(x => x.PasswordHash).IsRequired();
        });

        builder.Entity<IdentityRole<Guid>>(role =>
        {
            role.Property(x => x.Name).IsRequired();
            role.Property(x => x.NormalizedName).IsRequired();

            role.HasData(
                SeedRole("4a8995e0-7df1-4e2d-897d-44a487bc3fbb", "SuperAdmin"),
                SeedRole("18420a5b-56ed-4e2e-95b9-f0f2441dde2e", "MosqueAdmin"),
                SeedRole("81686352-6455-4eb1-ac5d-fd30dd8f969a", "Teacher"),
                SeedRole("9a35e8a8-603e-4a2c-bfba-657fcb671bea", "Guardian"),
                SeedRole("1c650c27-4634-4be3-8460-83dd4a760845", "Student"));
        });

        builder.Entity<IdentityUserRole<Guid>>()
            .HasIndex(x => x.UserId).IsUnique();

        builder.ApplyConfiguration(new UserSessionConfiguration());
        builder.ApplyConfiguration(new RefreshTokenConfiguration());
        builder.ApplyConfiguration(new AuditLogConfiguration());
        builder.ApplyConfiguration(new EducationalAttachmentConfiguration());
        builder.ApplyConfiguration(new EducationalCategoryConfiguration());
        builder.ApplyConfiguration(new EducationalContentConfiguration());
        builder.ApplyConfiguration(new EducationalSectionConfiguration());
        builder.ApplyConfiguration(new CircleLevelConfiguration());
        builder.ApplyConfiguration(new CircleConfiguration());
        builder.ApplyConfiguration(new CircleTeacherAssignmentConfiguration());
        builder.ApplyConfiguration(new CircleScheduleConfiguration());
        builder.ApplyConfiguration(new CircleSuspensionPeriodConfiguration());
        builder.ApplyConfiguration(new StudentEnrollmentConfiguration());
        builder.ApplyConfiguration(new EducationLevelConfiguration());
        builder.ApplyConfiguration(new MosqueConfiguration());
        builder.ApplyConfiguration(new MosqueAdminAssignmentConfiguration());
        builder.ApplyConfiguration(new TeacherConfiguration());
        builder.ApplyConfiguration(new TeacherMosqueMembershipConfiguration());
        builder.ApplyConfiguration(new StudentConfiguration());
        builder.ApplyConfiguration(new StudentMosqueMembershipConfiguration());
        builder.ApplyConfiguration(new GuardianConfiguration());
        builder.ApplyConfiguration(new StudentGuardianLinkConfiguration());
        builder.ApplyConfiguration(new NotificationConfiguration());
        builder.ApplyConfiguration(new UserDeviceConfiguration());
        builder.ApplyConfiguration(new NotificationOutboxConfiguration());
        builder.ApplyConfiguration(new RecitationRecordConfiguration());
        builder.ApplyConfiguration(new RevisionRecordConfiguration());
        builder.ApplyConfiguration(new HomeworkRecordConfiguration());
        builder.ApplyConfiguration(new CircleSessionConfiguration());
        builder.ApplyConfiguration(new AttendanceRecordConfiguration());
        builder.ApplyConfiguration(new TeacherCheckInConfiguration());
        builder.ApplyConfiguration(new ExaminationConfiguration());
        builder.ApplyConfiguration(new ExaminationQuestionConfiguration());
    }

    // Identity generates a random stamp by default. Seed values must be stable across builds.
    private static IdentityRole<Guid> SeedRole(string id, string name) => new(name)
    {
        Id = Guid.Parse(id),
        NormalizedName = name.ToUpperInvariant(),
        ConcurrencyStamp = id
    };
}
