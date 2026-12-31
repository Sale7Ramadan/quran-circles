using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Circles;
using QuranCircles.Data.Features.Education;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Reports.Models;
using QuranCircles.Data.Features.Students;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Reports;

internal sealed partial class ReportRepository(QuranCirclesDbContext db, EducationQueries education) : IReportRepository
{
    private IQueryable<StudentMosqueMembership> Members(EducationReader reader, Guid mosqueId)
    {
        var rows = db.StudentMosques.Where(m => m.MosqueId == mosqueId);
        return reader.Role switch
        {
            "Student" => rows.Where(m => db.Students.Any(s => s.Id == m.StudentId && s.UserId == reader.UserId)),
            "Guardian" => rows.Where(m => db.StudentGuardians.Any(g => g.StudentId == m.StudentId &&
                g.EndedAt == null && db.Guardians.Any(a => a.Id == g.GuardianId && a.UserId == reader.UserId))),
            "SuperAdmin" or "MosqueAdmin" => rows,
            _ => rows.Where(_ => false)
        };
    }

    private Task<string?> MosqueAsync(EducationReader reader, Guid id, CancellationToken ct)
    {
        var visible = db.Mosques.Where(m => m.Id == id && (reader.Role == "SuperAdmin" || m.IsActive));
        var members = Members(reader, id);
        visible = reader.Role switch
        {
            "SuperAdmin" => visible,
            "MosqueAdmin" => visible.Where(m => db.MosqueAdmins.Any(a => a.MosqueId == m.Id &&
                a.UserId == reader.UserId && a.EndedAt == null)),
            "Teacher" => visible.Where(m => db.TeacherMosques.Any(t => t.MosqueId == m.Id &&
                db.Teachers.Any(a => a.Id == t.TeacherId && a.UserId == reader.UserId))),
            "Student" or "Guardian" => visible.Where(m => members.Any()),
            _ => visible.Where(_ => false)
        };
        return visible.Select(m => m.Name).SingleOrDefaultAsync(ct);
    }

    public async Task<ReportOptions?> OptionsAsync(EducationReader reader, Guid mosqueId, CancellationToken ct)
    {
        if (reader.Role is not ("SuperAdmin" or "MosqueAdmin") || await MosqueAsync(reader, mosqueId, ct) == null)
            return null;
        return new(
            await db.Circles.Where(c => c.MosqueId == mosqueId).OrderBy(c => c.Name)
                .Select(c => new ReportName(c.Id, c.Name)).ToArrayAsync(ct),
            await db.Teachers.Where(t => db.TeacherMosques.Any(m => m.MosqueId == mosqueId && m.TeacherId == t.Id))
                .OrderBy(t => t.FullName).Select(t => new ReportName(t.Id, t.FullName)).ToArrayAsync(ct),
            await db.Students.Where(s => db.StudentMosques.Any(m => m.MosqueId == mosqueId && m.StudentId == s.Id))
                .OrderBy(s => s.FullName).Select(s => new ReportName(s.Id, s.FullName)).ToArrayAsync(ct),
            await db.CircleLevels.Where(l => l.MosqueId == mosqueId).OrderBy(l => l.DisplayOrder)
                .Select(l => new ReportName(l.Id, l.Name)).ToArrayAsync(ct));
    }

    private IQueryable<EducationContextData> Contexts(ReportQuery f)
    {
        var rows = education.VisibleContexts(f.Reader).Where(c => c.MosqueId == f.MosqueId);
        if (f.Reader.Role == "Teacher") rows = rows.Where(c => c.TeacherUserId == f.Reader.UserId);
        if (f.CircleId.HasValue) rows = rows.Where(c => c.CircleId == f.CircleId);
        if (f.LevelId.HasValue) rows = rows.Where(c => db.Circles.Any(x => x.Id == c.CircleId && x.LevelId == f.LevelId));
        if (f.TeacherId.HasValue) rows = rows.Where(c => c.TeacherId == f.TeacherId);
        if (f.StudentId.HasValue) rows = rows.Where(c => c.StudentId == f.StudentId);
        return rows;
    }

    public async Task<ReportData?> ReadAsync(ReportQuery f, CancellationToken ct)
    {
        // All dimensions, authorizations and aggregates describe the same committed snapshot.
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead, ct);
        var name = await MosqueAsync(f.Reader, f.MosqueId, ct);
        if (name == null) return null;
        var data = await SubjectsAsync(f, name, ct);
        if (data == null || (f.Export && !f.History && data.Total > f.Limit)) return data;
        var contexts = Contexts(f);
        if (f.History) await HistoryAsync(f, contexts, data, ct);
        else if (data.Rows.Length > 0) await TotalsAsync(f, contexts, data, ct);
        await tx.CommitAsync(ct);
        return data;
    }
}
