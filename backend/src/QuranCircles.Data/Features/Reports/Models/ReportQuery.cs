using QuranCircles.Data.Features.Education.Models;

namespace QuranCircles.Data.Features.Reports.Models;

public enum Breakdown { Circle, Teacher, Student }

public sealed record ReportQuery(EducationReader Reader, Guid MosqueId, DateOnly From, DateOnly Until,
    DateTime FromUtc, DateTime UntilUtc, Guid? CircleId, Guid? TeacherId, Guid? StudentId, Guid? LevelId,
    string Type, Breakdown Group, int Offset, int Limit, bool History, string ZoneId, bool Export);
