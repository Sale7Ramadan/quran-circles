using QuranCircles.BS.Features.Attendance;
using QuranCircles.BS.Features.Circles;
using QuranCircles.BS.Features.Reports.Models;
using QuranCircles.Data.Features.Reports.Models;

namespace QuranCircles.BS.Features.Reports;

internal sealed class ReportBuilder(AttendanceTime time, DateTime now)
{
    private static decimal? Percent(long numerator, long denominator) =>
        denominator == 0 ? null : Math.Round(100m * numerator / denominator, 1, MidpointRounding.AwayFromZero);

    private static int Recorded(AttendanceTotal x) => x.Present + x.Absent + x.Excused;
    private static decimal? Presence(AttendanceTotal x) => Percent(x.Present, Recorded(x));

    public ReportPage Build(ReportQuery q, ReportData data)
    {
        var type = q.Type;
        var attendance = data.Attendance.ToDictionary(x => x.Id);
        var exams = data.Exams.ToDictionary(x => x.Id);
        var pages = data.Pages.ToDictionary(x => (x.Id, x.Kind));
        var metrics = new List<ReportMetric>();
        if (data.ActiveMembers.HasValue) metrics.Add(new("أعضاء الجامع الآن", data.ActiveMembers));
        if (data.Enrolled.HasValue) metrics.Add(new("المسجّلون بحلقات الآن", data.Enrolled));
        if (type is not ("recitations" or "revisions" or "examinations"))
            metrics.Add(new("الحضور %", Percent(data.Attendance.Sum(a => (long)a.Present), data.Attendance.Sum(a => (long)Recorded(a)))));
        if (type is not ("recitations" or "revisions" or "attendance"))
            metrics.Add(new("النجاح %", Percent(data.Exams.Sum(e => (long)e.Passed), data.Exams.Sum(e => (long)e.Count))));
        if (q.History) return History(q, data, metrics);

        var (title, columns) = Heading(type, data.Timetable != null);
        var (coverage, incomplete) = Coverage(q, data.Timetable);
        ReportRow Row(ReportName subject)
        {
            var id = subject.Id;
            var name = subject.Name;
            var a = attendance.GetValueOrDefault(id) ?? new AttendanceTotal(id, 0, 0, 0);
            var e = exams.GetValueOrDefault(id) ?? new ExamTotal(id, 0, 0);
            var success = Percent(e.Passed, e.Count);
            var rec = pages.GetValueOrDefault((id, 1));
            var rev = pages.GetValueOrDefault((id, 2));
            var range = type == "recitations" ? rec : rev;
            object?[] values = type switch
            {
                "circles" when data.Timetable != null => [name, data.CurrentTeachers.GetValueOrDefault(id),
                    data.StudentCounts.GetValueOrDefault(id), Recorded(a), Presence(a), coverage[id], e.Count, success],
                "overview" when data.Timetable != null => [name, data.CurrentTeachers.GetValueOrDefault(id),
                    data.StudentCounts.GetValueOrDefault(id), Presence(a), coverage[id], success],
                "overview" or "circles" => [name, data.StudentCounts.GetValueOrDefault(id), Presence(a), success],
                "teachers" => [name, Recorded(a), Presence(a), e.Passed, e.Count, success],
                "students" => [name, Presence(a), rec?.DistinctPages ?? 0, rev?.DistinctPages ?? 0,
                    pages.GetValueOrDefault((id, 3))?.Count ?? 0, e.Passed, e.Count, success],
                "attendance" => [name, a.Present, a.Absent, a.Excused, Recorded(a), Presence(a)],
                "examinations" => [name, e.Passed, e.Count - e.Passed, e.Count, success],
                _ => [name, range?.Count ?? 0, range?.Pages ?? 0L, range?.DistinctPages ?? 0]
            };
            return new(id, values);
        }
        var note = type switch
        {
            "recitations" or "revisions" => "الصفحات المختلفة تُحسب مرة واحدة لكل طالب ضمن الفترة، ولا تدل وحدها على الإتقان.",
            "overview" or "circles" when data.Timetable != null =>
                "يكفي تسجيل طالب واحد لاحتساب الموعد. لا يدخل الموعد المستقبلي في العدد." +
                (incomplete ? " التغطية جزئية لبعض الحلقات. نحسب المواعيد الموثوقة فقط من بداية التاريخ المتاح." : ""),
            "attendance" => "النسبة من الحالات المسجّلة، بما فيها الغياب بعذر. لا يُحسب غير المسجّل غائباً.",
            _ => null
        };
        return new(data.Mosque, title, q.From, q.Until.AddDays(-1), columns, data.Rows.Select(Row).ToArray(),
            metrics.ToArray(), note, q.Offset / q.Limit + 1, q.Limit, data.Total);
    }

    private static (string Title, string[] Columns) Heading(string type, bool coverage) => type switch
    {
        "circles" when coverage => ("الحلقات", ["الحلقة", "المعلم الحالي", "طلاب الفترة", "حالات مسجّلة", "الحضور %", "مواعيد فيها تسجيل", "الاختبارات", "النجاح %"]),
        "overview" or "circles" => (type == "overview" ? "نظرة عامة" : "الحلقات",
            coverage ? ["الحلقة", "المعلم الحالي", "طلاب الفترة", "الحضور %", "مواعيد فيها تسجيل", "النجاح %"]
                : ["الحلقة", "طلاب الفترة", "الحضور %", "النجاح %"]),
        "teachers" => ("المعلمون", ["المعلم", "حالات الحضور والغياب", "الحضور %", "ناجح", "الاختبارات", "النجاح %"]),
        "students" => ("الطلاب", ["الطالب", "الحضور %", "صفحات تسميع مختلفة", "صفحات مراجعة مختلفة", "الواجبات", "ناجح", "الاختبارات", "النجاح %"]),
        "attendance" => ("الحضور", ["الطالب", "حاضر", "غائب", "بعذر", "المسجّل", "الحضور %"]),
        "examinations" => ("الاختبارات", ["الطالب", "ناجح", "راسب", "الإجمالي", "النجاح %"]),
        _ => (type == "recitations" ? "التسميع" : "المراجعة", ["الطالب", "السجلات", "الصفحات مع التكرار", "الصفحات المختلفة"])
    };

    private (Dictionary<Guid, string?> Values, bool Partial) Coverage(ReportQuery q, Timetable? table)
    {
        Dictionary<Guid, string?> values = [];
        if (table == null) return (values, false);
        var schedules = table.Schedules.ToLookup(s => s.CircleId);
        var periods = table.Periods.ToLookup(p => p.CircleId);
        var recorded = table.Recorded.ToHashSet();
        var partial = false;
        foreach (var circle in table.Circles)
        {
            var history = new CircleScheduleHistory(circle, schedules[circle.Id].ToArray(), periods[circle.Id].ToArray(), time);
            int expected = 0, saved = 0;
            bool unknown = false;
            for (var date = q.From; date < q.Until; date = date.AddDays(1))
            {
                var due = history.IsExpectedOn(date, now);
                if (due == null) unknown = true;
                if (due != true) continue;
                expected++;
                if (recorded.Contains(new(circle.Id, date))) saved++;
            }
            partial |= unknown;
            values[circle.Id] = expected == 0 ? (unknown ? "تاريخ غير مكتمل" : "لا مواعيد") :
                $"{saved} من {expected}" + (unknown ? " (جزئي)" : "");
        }
        return (values, partial);
    }

    private ReportPage History(ReportQuery q, ReportData data, List<ReportMetric> metrics)
    {
        var rows = data.History.Select(x => new ReportRow(x.Id,
            [x.Day.ToString("yyyy-MM-dd"), x.Circle, x.Teacher,
                x.Kind switch { 1 => "تسميع", 2 => "مراجعة", 3 => "واجب", 4 => "اختبار", _ => "حضور" },
                x.Kind switch
                {
                    5 => x.Status switch { 1 => "حاضر", 2 => "غائب", _ => "غائب بعذر" },
                    4 => x.Title + (x.Status == 1 ? " · ناجح" : " · راسب"),
                    _ => $"ص {x.First} إلى {x.Last}" + (x.Due.HasValue ? $" · الاستحقاق {x.Due:yyyy-MM-dd}" : "")
                }])).ToArray();
        return new(data.Mosque, "سجل الطالب · " + data.Rows.Single().Name, q.From, q.Until.AddDays(-1),
            ["التاريخ", "الحلقة", "المعلم", "النشاط", "التفاصيل"], rows, metrics.ToArray(), null,
            q.Offset / q.Limit + 1, q.Limit, data.HistoryCount);
    }
}
