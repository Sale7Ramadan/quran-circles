using QuranCircles.BS.Features.Circles;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Enrollments;
using QuranCircles.Data.Features.Students;

namespace QuranCircles.BS.Features.Enrollments;

public sealed class EnrollmentReadService(IEnrollmentRepository enrollments, ICircleReadRepository reads,
    ICircleRepository circles, IStudentRepository students, EnrollmentAccess access)
{
    public async Task<EnrollmentRosterResponse> RosterAsync(Guid mosqueId, Guid circleId,
        int page, int pageSize, string? search, CancellationToken ct)
    {
        EnrollmentAccess.Page(page, pageSize, search);
        var scope = access.Scope();
        if (await circles.GetAsync(scope, mosqueId, circleId, ct) == null)
            throw new EnrollmentException(EnrollmentError.Missing);
        return EnrollmentMapping.Roster(await reads.RosterAsync(scope, mosqueId, circleId,
            page, pageSize, search, ct), page, pageSize);
    }

    public async Task<CircleEnrollmentSummary> SummaryAsync(Guid mosqueId, Guid circleId, CancellationToken ct)
    {
        var scope = access.Scope();
        if (await circles.GetAsync(scope, mosqueId, circleId, ct) == null)
            throw new EnrollmentException(EnrollmentError.Missing);
        var counts = await reads.CountsAsync(scope, mosqueId, circleId, ct);
        return new(circleId, counts.CurrentEnrollmentCount, counts.EndedEnrollmentCount);
    }

    public async Task<StudentCircleResponse> OwnCircleAsync(CancellationToken ct)
    {
        var userId = access.UserId("Student");
        if (await students.GetOwnAsync(userId, ct) == null) throw new EnrollmentException(EnrollmentError.Missing);
        var current = await enrollments.OwnCurrentAsync(userId, ct);
        if (current == null) return new(null, null, null, []);
        var teacher = await enrollments.OwnTeacherAsync(userId, current.Enrollment.CircleId, ct);
        var schedules = await enrollments.OwnSchedulesAsync(userId, current.Enrollment.CircleId, ct);
        return new(EnrollmentMapping.Details(current), teacher?.TeacherId, teacher?.FullName,
            schedules.Select(s => new CircleScheduleInput(s.DayOfWeek, s.StartTime, s.EndTime)).ToArray());
    }

    public async Task<EnrollmentListResponse> OwnHistoryAsync(int page, int pageSize, CancellationToken ct)
    {
        EnrollmentAccess.Page(page, pageSize);
        var userId = access.UserId("Student");
        if (await students.GetOwnAsync(userId, ct) == null) throw new EnrollmentException(EnrollmentError.Missing);
        return EnrollmentMapping.List(await enrollments.OwnHistoryAsync(userId, page, pageSize, ct), page, pageSize);
    }
}
