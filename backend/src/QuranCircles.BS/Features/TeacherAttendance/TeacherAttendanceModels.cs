namespace QuranCircles.BS.Features.TeacherAttendance;

public sealed record TeacherToday(DateOnly Date, bool CanSubmit, string? LessonTopic, DateTime? SubmittedAt);
public sealed record TeacherAttendanceRow(DateOnly Date, string TeacherName, string CircleName,
    string? LessonTopic, DateTime? SubmittedAt);
public sealed record TeacherAttendanceReport(DateOnly From, DateOnly To, int Recorded, int Unrecorded,
    int TotalCount, TeacherAttendanceRow[] Items);
