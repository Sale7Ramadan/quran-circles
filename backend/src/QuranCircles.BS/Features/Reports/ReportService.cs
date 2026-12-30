using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.Attendance;
using QuranCircles.BS.Features.Education;
using QuranCircles.BS.Features.Reports.Models;
using QuranCircles.Data.Features.Reports;
using QuranCircles.Data.Features.Reports.Models;

namespace QuranCircles.BS.Features.Reports;

public sealed class ReportService(IReportRepository reports, EducationAccess access, AttendanceTime time)
{
    private const int MaxExport = 2000;

    public async Task<ReportChoices> OptionsAsync(Guid mosqueId, CancellationToken ct)
    {
        var options = await reports.OptionsAsync(access.Reader("SuperAdmin", "MosqueAdmin"), mosqueId, ct)
            ?? throw new EducationException(EducationError.Missing);
        static FilterOption[] Map(ReportName[] values) => values.Select(v => new FilterOption(v.Id, v.Name)).ToArray();
        return new(Map(options.Circles), Map(options.Teachers), Map(options.Students), Map(options.Levels));
    }

    public async Task<ReportPage> GetAsync(Guid mosqueId, string type, ReportFilter filter, bool export, CancellationToken ct)
    {
        var actor = access.Reader("SuperAdmin", "MosqueAdmin", "Teacher", "Student", "Guardian");
        if (actor.Role is "Guardian" or "Student" && (export || type != "students" || filter.StudentId == null))
            throw new AccountException(AccountError.Forbidden);

        var group = type switch
        {
            "overview" or "circles" => Breakdown.Circle,
            "teachers" => Breakdown.Teacher,
            "students" or "attendance" or "recitations" or "revisions" or "examinations" => Breakdown.Student,
            _ => throw new EducationException(EducationError.Missing)
        };
        var today = time.Today;
        var first = filter.From ?? new DateOnly(today.Year, today.Month, 1);
        var last = filter.To ?? today;
        if (first.Year < 1900 || last < first || last > today || last.DayNumber - first.DayNumber >= 366 ||
            filter.Page < 1 || filter.PageSize is < 1 or > 100 || (long)filter.Page * filter.PageSize > int.MaxValue ||
            filter.CircleId == Guid.Empty || filter.StudentId == Guid.Empty || filter.TeacherId == Guid.Empty ||
            filter.LevelId == Guid.Empty || filter.History && (type != "students" || filter.StudentId == null))
            throw new EducationException(EducationError.InvalidInput, "تحقق من الفلاتر. الفترة حتى 366 يوماً وتنتهي اليوم أو قبله.");
        var until = last.AddDays(1);
        var query = new ReportQuery(actor, mosqueId, first, until, time.Instant(first, TimeOnly.MinValue),
            time.Instant(until, TimeOnly.MinValue), filter.CircleId, filter.TeacherId, filter.StudentId, filter.LevelId,
            type, group, export ? 0 : (filter.Page - 1) * filter.PageSize, export ? MaxExport : filter.PageSize,
            filter.History, time.ZoneId, export);
        var data = await reports.ReadAsync(query, ct) ?? throw new EducationException(EducationError.Missing);
        if (export && (filter.History ? data.HistoryCount : data.Total) > MaxExport)
            throw new EducationException(EducationError.Conflict, "النتيجة أكبر من 2000 صف. ضيّق الفترة أو الفلاتر.");
        var page = new ReportBuilder(time, access.Now).Build(query, data);
        if (!export) return page;
        var labels = new List<string>();
        if (data.LevelName != null) labels.Add("المستوى " + data.LevelName);
        if (data.CircleName != null) labels.Add("الحلقة " + data.CircleName);
        if (data.TeacherName != null) labels.Add("المعلم " + data.TeacherName);
        if (data.StudentName != null) labels.Add("الطالب " + data.StudentName);
        return page with { FilterSummary = labels.Count == 0 ? null : string.Join("  ·  ", labels) };
    }
}
