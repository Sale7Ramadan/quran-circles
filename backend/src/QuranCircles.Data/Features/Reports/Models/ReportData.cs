using QuranCircles.Data.Features.Circles;

namespace QuranCircles.Data.Features.Reports.Models;

public sealed record ReportName(Guid Id, string Name);
public sealed record ReportOptions(ReportName[] Circles, ReportName[] Teachers, ReportName[] Students, ReportName[] Levels);
public sealed record MosqueCounts(int Students, int Teachers, int ActiveCircles, int Unenrolled);
public sealed record AttendanceTotal(Guid Id, int Present, int Absent, int Excused);
public sealed record ExamTotal(Guid Id, int Passed, int Count);
public sealed record PageTotal(Guid Id, int Kind, int Count, long Pages, int DistinctPages);
public sealed record RecordedDay(Guid CircleId, DateOnly Date);
public sealed record Timetable(Circle[] Circles, CircleSchedule[] Schedules, CircleSuspensionPeriod[] Periods,
    RecordedDay[] Recorded);
public sealed record StudentEvent(Guid Id, DateOnly Day, string Circle, string Teacher, int Kind, string? Title,
    int? First, int? Last, short? Status, DateOnly? Due);
public sealed class ReportData
{
    public required string Mosque { get; init; }
    public required ReportName[] Rows { get; init; }
    public required int Total { get; init; }
    public string? CircleName { get; set; }
    public string? TeacherName { get; set; }
    public string? LevelName { get; set; }
    public string? StudentName { get; set; }
    public MosqueCounts? Current { get; set; }
    public Dictionary<Guid, int> CurrentStudentCounts { get; set; } = [];
    public Dictionary<Guid, string> CurrentTeachers { get; set; } = [];
    public AttendanceTotal[] Attendance { get; set; } = [];
    public ExamTotal[] Exams { get; set; } = [];
    public List<PageTotal> Pages { get; set; } = [];
    public Timetable? Timetable { get; set; }
    public int HistoryCount { get; set; }
    public List<StudentEvent> History { get; set; } = [];
}
