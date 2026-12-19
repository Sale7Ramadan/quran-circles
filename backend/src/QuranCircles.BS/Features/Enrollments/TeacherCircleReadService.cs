using QuranCircles.Data.Features.Enrollments;

namespace QuranCircles.BS.Features.Enrollments;

public sealed class TeacherCircleReadService(ICircleReadRepository reads, EnrollmentAccess access)
{
    public async Task<TeacherCircleListResponse> AdminCirclesAsync(Guid mosqueId, Guid teacherId,
        bool history, int page, int pageSize, CancellationToken ct)
    {
        EnrollmentAccess.Page(page, pageSize);
        var scope = access.Scope();
        if (!await reads.HasTeacherMembershipAsync(scope, mosqueId, teacherId, ct))
            throw new EnrollmentException(EnrollmentError.Missing);
        return EnrollmentMapping.TeacherCircles(await reads.TeacherCirclesAsync(scope, mosqueId,
            teacherId, history, page, pageSize, ct), page, pageSize);
    }

    public async Task<TeacherCircleListResponse> OwnCirclesAsync(bool history, int page, int pageSize, CancellationToken ct)
    {
        EnrollmentAccess.Page(page, pageSize);
        var userId = access.UserId("Teacher");
        return EnrollmentMapping.TeacherCircles(await reads.OwnCirclesAsync(userId, history,
            page, pageSize, ct), page, pageSize);
    }

    public async Task<TeacherScheduleListResponse> OwnSchedulesAsync(int page, int pageSize, CancellationToken ct)
    {
        EnrollmentAccess.Page(page, pageSize);
        var data = await reads.OwnSchedulesAsync(access.UserId("Teacher"), page, pageSize, ct);
        int pages = (int)Math.Ceiling(data.TotalCount / (double)pageSize);
        return new(data.Items.Select(s => new TeacherScheduleDetails(s.CircleId, s.CircleName,
            s.MosqueId, s.MosqueName, s.IsCircleActive, s.DayOfWeek, s.StartTime, s.EndTime)).ToArray(),
            page, pageSize, data.TotalCount, pages, page < pages, page > 1);
    }

    public async Task<EnrollmentRosterResponse> OwnRosterAsync(Guid circleId, int page,
        int pageSize, string? search, CancellationToken ct)
    {
        EnrollmentAccess.Page(page, pageSize, search);
        var userId = access.UserId("Teacher");
        if (!await reads.CanReadOwnCircleAsync(userId, circleId, ct))
            throw new EnrollmentException(EnrollmentError.Missing);
        return EnrollmentMapping.Roster(await reads.OwnRosterAsync(userId, circleId,
            page, pageSize, search, ct), page, pageSize);
    }
}
