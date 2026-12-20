using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Circles.Models;

namespace QuranCircles.BS.Features.Circles;

internal static class CircleMapping
{
    public static CircleDetails Details(Circle c) =>
        new(c.Id, c.MosqueId, c.Name, c.Description, (short)c.Gender, c.LevelId,
            c.IsActive, c.CreatedAt, c.UpdatedAt, c.Version);

    public static CircleTeacherDetails Teacher(CircleTeacherEntry entry) =>
        new(entry.Assignment.Id, entry.TeacherId, entry.Assignment.TeacherMosqueId,
            entry.FullName, entry.IsAccountActive, entry.Assignment.AssignedAt, entry.Assignment.EndedAt);

    public static CircleScheduleInput Schedule(CircleSchedule s) => new(s.DayOfWeek, s.StartTime, s.EndTime);
}
