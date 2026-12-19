namespace QuranCircles.BS.Features.Enrollments;

public sealed record StudentCircleResponse(EnrollmentDetails? Enrollment, Guid? TeacherId, string? TeacherName,
    IReadOnlyList<QuranCircles.BS.Features.Circles.CircleScheduleInput> Schedules);
