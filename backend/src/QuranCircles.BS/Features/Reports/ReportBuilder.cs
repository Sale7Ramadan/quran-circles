using QuranCircles.BS.Features.Attendance;
using QuranCircles.BS.Features.Circles;
using QuranCircles.BS.Features.Reports.Models;
using QuranCircles.Data.Features.Reports.Models;

namespace QuranCircles.BS.Features.Reports;

internal sealed class ReportBuilder(AttendanceTime time, DateTime now)
{
    public ReportPage Build(ReportQuery q, ReportData data)
    {
        if (q.History) return History(q, data);
        var type = q.Type;
        var attendance = data.Attendance.ToDictionary(x => x.Id);
        var exams = data.Exams.ToDictionary(x => x.Id);
        var pages = data.Pages.ToDictionary(x => (x.Id, x.Kind));
        ReportMetric[] metrics = data.Current is { } current ?
        [
            new("الطلاب", current.Students),
            new("المعلمون", current.Teachers),
            new("الحلقات الفعالة", current.ActiveCircles),
            new("طلاب بلا حلقة", current.Unenrolled)
        ] : [];

        var (title, columns) = Heading(type, data.Timetable != null);
        var (coverage, incomplete) = Coverage(q, data.Timetable);
        ReportRow Row(ReportName subject)
        {
            var id = subject.Id;
            var name = subject.Name;
            var a = attendance.GetValueOrDefault(id) ?? new AttendanceTotal(id, 0, 0, 0);
            var e = exams.GetValueOrDefault(id) ?? new ExamTotal(id, 0, 0);
            var failed = e.Count - e.Passed;
            var rec = pages.GetValueOrDefault((id, 1));
            var rev = pages.GetValueOrDefault((id, 2));
            var range = type == "recitations" ? rec : rev;
            object?[] values = type switch
            {
                "overview" or "circles" when data.Timetable != null => [name, data.CurrentTeachers.GetValueOrDefault(id),
                    CurrentStudentCount(id, data), coverage[id], e.Count, e.Passed, failed],
                "overview" or "circles" => [name, CurrentStudentCount(id, data), e.Count, e.Passed, failed],
                "teachers" => [name, a.Present, a.Absent, a.Excused, e.Count, e.Passed, failed],
                "students" => [name, a.Present, a.Absent, a.Excused, rec?.DistinctPages ?? 0,
                    rev?.DistinctPages ?? 0, e.Passed, failed],
                "attendance" => [name, a.Present, a.Absent, a.Excused, a.Present + a.Absent + a.Excused],
                "examinations" => [name, e.Count, e.Passed, failed],
                _ => [name, range?.Count ?? 0, range?.Pages ?? 0L, range?.DistinctPages ?? 0]
            };
            return new(id, values);
        }
        var note = type switch
        {
            "recitations" => "السجلات تشمل كل المحاولات. تُحتسب صفحات التسميع المقيّمة بجيد أو أعلى فقط.",
            "revisions" => "الصفحات المختلفة تُحسب مرة واحدة لكل طالب ضمن الفترة، ولا تدل وحدها على الإتقان.",
            "overview" or "circles" when data.Timetable != null =>
                "يُحسب الموعد إذا سُجّلت حالة طالب واحد على الأقل. تُستبعد المواعيد القادمة وفترات الإيقاف." +
                (incomplete ? " التغطية جزئية لبعض الحلقات. نحسب المواعيد الموثوقة فقط من بداية التاريخ المتاح." : ""),
            "attendance" => "لا يُحسب الطالب غائباً إذا لم تُسجّل له حالة.",
            "students" or "teachers" or "examinations" => "ناجح وراسب هما عدد الاختبارات حسب النتيجة.",
            _ => null
        };
        return new(data.Mosque, title, q.From, q.Until.AddDays(-1), columns, data.Rows.Select(Row).ToArray(),
            metrics, note, q.Offset / q.Limit + 1, q.Limit, data.Total);
    }

    private static int? CurrentStudentCount(Guid circleId, ReportData data) =>
        data.CurrentStudentCounts.TryGetValue(circleId, out var count) ? count : null;

    private static (string Title, string[] Columns) Heading(string type, bool coverage) => type switch
    {
        "overview" or "circles" => (type == "overview" ? "نظرة عامة" : "الحلقات",
            coverage ? ["الحلقة", "المعلم الحالي", "طلاب الحلقة الآن", "المواعيد المسجّلة", "الاختبارات", "ناجح", "راسب"]
                : ["الحلقة", "طلاب الحلقة الآن", "الاختبارات", "ناجح", "راسب"]),
        "teachers" => ("المعلمون", ["المعلم", "حضور", "غياب", "بعذر", "الاختبارات", "ناجح", "راسب"]),
        "students" => ("الطلاب", ["الطالب", "حضور", "غياب", "بعذر", "صفحات منجزة مختلفة", "صفحات مراجعة مختلفة", "ناجح", "راسب"]),
        "attendance" => ("الحضور", ["الطالب", "حضور", "غياب", "بعذر", "المسجّل"]),
        "examinations" => ("الاختبارات", ["الطالب", "الاختبارات", "ناجح", "راسب"]),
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

    private static ReportPage History(ReportQuery q, ReportData data)
    {
        var rows = data.History.Select(x => new ReportRow(x.Id,
            [x.Day.ToString("yyyy-MM-dd"), x.Circle, x.Teacher,
                x.Kind switch { 1 => "تسميع", 2 => "مراجعة", 3 => "واجب", 4 => "اختبار", _ => "حضور" },
                x.Kind switch
                {
                    1 => $"ص {x.First} إلى {x.Last} · " + (x.Status switch
                    {
                        1 => "ممتاز", 2 => "جيد جداً", 3 => "جيد", 4 => "بحاجة لإعادة", _ => "غير مقيّم"
                    }),
                    5 => x.Status switch { 1 => "حاضر", 2 => "غائب", _ => "غائب بعذر" },
                    4 => x.Title + (x.Status == 1 ? " · ناجح" : " · راسب"),
                    _ => $"ص {x.First} إلى {x.Last}" + (x.Due.HasValue ? $" · الاستحقاق {x.Due:yyyy-MM-dd}" : "")
                }])).ToArray();
        return new(data.Mosque, "سجل الطالب · " + data.Rows.Single().Name, q.From, q.Until.AddDays(-1),
            ["التاريخ", "الحلقة", "المعلم", "النشاط", "التفاصيل"], rows, [], null,
            q.Offset / q.Limit + 1, q.Limit, data.HistoryCount);
    }
}
