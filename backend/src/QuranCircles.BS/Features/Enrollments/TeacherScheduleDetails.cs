namespace QuranCircles.BS.Features.Enrollments;

public sealed record TeacherScheduleDetails(Guid CircleId, string CircleName, Guid MosqueId, string MosqueName,
    bool IsCircleActive, short DayOfWeek, TimeOnly StartTime, TimeOnly EndTime);
