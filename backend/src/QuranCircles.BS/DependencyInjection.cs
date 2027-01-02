using QuranCircles.BS.Features.Audit;
using Microsoft.Extensions.DependencyInjection;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Attendance;
using QuranCircles.BS.Features.TeacherAttendance;
using QuranCircles.BS.Features.Reports;
using QuranCircles.BS.Features.Auth;
using QuranCircles.BS.Features.Library;
using QuranCircles.BS.Features.CircleLevels;
using QuranCircles.BS.Features.Circles;
using QuranCircles.BS.Features.Education;
using QuranCircles.BS.Features.EducationLevels;
using QuranCircles.BS.Features.Enrollments;
using QuranCircles.BS.Features.Examinations;
using QuranCircles.BS.Features.Guardians;
using QuranCircles.BS.Features.Homeworks;
using QuranCircles.BS.Features.MosqueAdmins;
using QuranCircles.BS.Features.Mosques;
using QuranCircles.BS.Features.Notifications;
using QuranCircles.BS.Features.Recitations;
using QuranCircles.BS.Features.Revisions;
using QuranCircles.BS.Features.Sessions;
using QuranCircles.BS.Features.Students;
using QuranCircles.BS.Features.Teachers;

namespace QuranCircles.BS;

public static class DependencyInjection
{
    public static IServiceCollection AddBusinessServices(this IServiceCollection services) =>
        services.AddSingleton(TimeProvider.System)
            .AddSingleton<QuranPageRangeValidator>()
            .AddScoped<NotificationService>()
            .AddScoped<NotificationInboxService>()
            .AddScoped<DeviceRegistrationService>()
            .AddScoped<NotificationDispatchService>()
            .AddScoped<NotificationCleanupService>()
            .AddScoped<EducationAccess>()
            .AddSingleton<AttendanceTime>()
            .AddScoped<AttendanceAccess>()
            .AddScoped<AttendanceReadService>()
            .AddScoped<AttendanceService>()
            .AddScoped<TeacherAttendanceService>()
            .AddScoped<TeacherAttendanceReports>()
            .AddScoped<ReportService>()
            .AddScoped<AuditService>()
            .AddScoped<AuditReadService>()
            .AddScoped<StudentEducationService>()
            .AddScoped<RecitationService>()
            .AddScoped<RecitationReadService>()
            .AddScoped<RevisionService>()
            .AddScoped<RevisionReadService>()
            .AddScoped<HomeworkService>()
            .AddScoped<HomeworkReadService>()
            .AddScoped<ExaminationService>()
            .AddScoped<ExaminationReadService>()
            .AddScoped<AccountService>()
            .AddScoped<AuthService>()
            .AddScoped<SessionService>()
            .AddScoped<MosqueService>()
            .AddScoped<EducationLevelService>()
            .AddScoped<LibraryService>()
            .AddScoped<CircleLevelService>()
            .AddScoped<CircleAccess>()
            .AddScoped<CircleLifecycle>()
            .AddScoped<CircleService>()
            .AddScoped<CircleTeacherService>()
            .AddScoped<CircleScheduleService>()
            .AddScoped<EnrollmentAccess>()
            .AddScoped<EnrollmentLifecycle>()
            .AddScoped<EnrollmentService>()
            .AddScoped<EnrollmentReadService>()
            .AddScoped<TeacherCircleReadService>()
            .AddScoped<TeacherService>()
            .AddScoped<TeacherMembershipService>()
            .AddScoped<StudentService>()
            .AddScoped<StudentMembershipService>()
            .AddScoped<GuardianAccess>()
            .AddScoped<GuardianService>()
            .AddScoped<GuardianLinkService>()
            .AddScoped<MosqueAdminAccountService>()
            .AddScoped<MosqueAdminAssignmentService>();
}
