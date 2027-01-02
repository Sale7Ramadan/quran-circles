using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using QuranCircles.Data.Features.Accounts;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Attendance;
using QuranCircles.Data.Features.TeacherAttendance;
using QuranCircles.Data.Features.Library;
using QuranCircles.Data.Features.CircleLevels;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Education;
using QuranCircles.Data.Features.Reports;
using QuranCircles.Data.Features.EducationLevels;
using QuranCircles.Data.Features.Enrollments;
using QuranCircles.Data.Features.Examinations;
using QuranCircles.Data.Features.Guardians;
using QuranCircles.Data.Features.Homeworks;
using QuranCircles.Data.Features.MosqueAdmins;
using QuranCircles.Data.Features.Mosques;
using QuranCircles.Data.Features.Notifications;
using QuranCircles.Data.Features.Recitations;
using QuranCircles.Data.Features.Revisions;
using QuranCircles.Data.Features.Sessions;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Features.Teachers;
using QuranCircles.Data.Identity;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data;

public static class DependencyInjection
{
    public static IServiceCollection AddDataServices(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("QuranCircles");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:QuranCircles is required.");
        }

        NpgsqlConnectionStringBuilder settings;
        try
        {
            settings = new NpgsqlConnectionStringBuilder(connectionString);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
        {
            throw new InvalidOperationException("ConnectionStrings:QuranCircles has an invalid format.");
        }

        if (string.IsNullOrWhiteSpace(settings.Host) || string.IsNullOrWhiteSpace(settings.Database))
        {
            throw new InvalidOperationException("ConnectionStrings:QuranCircles requires Host and Database.");
        }

        services.AddDbContext<QuranCirclesDbContext>(options => options.UseNpgsql(connectionString));

        // Keep the seven Identity tables with text login keys and no passkey table.
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Stores.SchemaVersion = IdentitySchemaVersions.Version1;
                options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789._-";
                options.Password.RequiredLength = PasswordValidator.MinimumLength;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireDigit = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<QuranCirclesDbContext>()
            .AddDefaultTokenProviders()
            .AddPasswordValidator<PasswordValidator>()
            .AddUserValidator<UserNameValidator>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAccountRepository, IdentityAccountRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationInboxRepository, NotificationInboxRepository>();
        services.AddScoped<EducationQueries>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IAttendanceRepository, AttendanceRepository>();
        services.AddScoped<ITeacherAttendanceRepository, TeacherAttendanceRepository>();
        services.AddScoped<IEducationContextRepository, EducationContextRepository>();
        services.AddScoped<IStudentEducationRepository, StudentEducationRepository>();
        services.AddScoped<IRecitationRepository, RecitationRepository>();
        services.AddScoped<IRevisionRepository, RevisionRepository>();
        services.AddScoped<IHomeworkRepository, HomeworkRepository>();
        services.AddScoped<IExaminationRepository, ExaminationRepository>();
        services.AddScoped<IUserDeviceRepository, UserDeviceRepository>();
        services.AddScoped<INotificationDispatchRepository, NotificationDispatchRepository>();
        services.AddScoped<IAuditRepository, AuditRepository>();
        services.AddScoped<IEducationLevelRepository, EducationLevelRepository>();
        services.AddScoped<ILibraryRepository, LibraryRepository>();
        services.AddScoped<ICircleLevelRepository, CircleLevelRepository>();
        services.AddScoped<ICircleRepository, CircleRepository>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<ICircleReadRepository, CircleReadRepository>();
        services.AddScoped<ITeacherRepository, TeacherRepository>();
        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<IGuardianRepository, GuardianRepository>();
        services.AddScoped<IMosqueRepository, MosqueRepository>();
        services.AddScoped<IMosqueAdminRepository, MosqueAdminRepository>();

        return services;
    }
}
