using QuranCircles.Data.Features.Education;
using QuranCircles.Data.Features.Education.Models;
using QuranCircles.Data.Features.Guardians;

namespace QuranCircles.BS.Features.Education;

public sealed class StudentEducationService(IStudentEducationRepository records, IGuardianRepository guardians,
    EducationAccess access)
{
    public async Task<StudentContact[]> ContactsAsync(Guid mosqueId, Guid studentId, CancellationToken ct)
    {
        var reader = access.Reader("Teacher", "Guardian");
        var contacts = await records.ContactsAsync(reader, mosqueId, studentId, ct);
        return contacts.Where(x => !string.IsNullOrWhiteSpace(x.PhoneNumber))
            .Select(x => new StudentContact(x.Role, x.PhoneNumber)).Distinct().ToArray();
    }

    public async Task<StudentEducationSummary> GetAsync(Guid mosqueId, Guid studentId, Guid? enrollmentId,
        string? from, string? to, CancellationToken ct)
    {
        var reader = access.Reader("SuperAdmin", "MosqueAdmin", "Teacher");
        var filter = EducationAccess.Filter(1, 1, enrollmentId, from, to);
        if (!await records.HasReadContextAsync(reader, mosqueId, studentId, ct)) throw new EducationException(EducationError.Missing);
        return await ReadAsync(reader, mosqueId, studentId, filter, ct);
    }

    public async Task<StudentEducationSummary> OwnAsync(Guid? enrollmentId, string? from, string? to, CancellationToken ct)
    {
        var reader = access.Reader("Student");
        var filter = EducationAccess.Filter(1, 1, enrollmentId, from, to);
        var id = await records.OwnStudentIdAsync(reader.UserId, ct) ?? throw new EducationException(EducationError.Missing);
        return await ReadAsync(reader, null, id, filter, ct);
    }

    public async Task<StudentEducationSummary> ChildAsync(Guid studentId, Guid? enrollmentId,
        string? from, string? to, CancellationToken ct)
    {
        var reader = access.Reader("Guardian");
        var filter = EducationAccess.Filter(1, 1, enrollmentId, from, to);
        if (await guardians.OwnChildAsync(reader.UserId, studentId, ct) == null) throw new EducationException(EducationError.Missing);
        return await ReadAsync(reader, null, studentId, filter, ct);
    }

    private async Task<StudentEducationSummary> ReadAsync(EducationReader reader, Guid? mosqueId, Guid studentId,
        EducationFilter filter, CancellationToken ct)
    {
        var counts = await records.SummaryAsync(reader, mosqueId, studentId, filter, ct);
        EducationRecordTotals Totals(short kind)
        {
            var row = counts.SingleOrDefault(r => r.Kind == kind);
            return row == null ? new(0, 0, 0) : new(row.RecordCount, row.TotalPages, row.UniquePages);
        }
        var homework = counts.SingleOrDefault(r => r.Kind == 3);
        return new(studentId, mosqueId, Totals(1), Totals(2),
            homework == null ? new(0, 0) : new(homework.RecordCount, homework.TotalPages));
    }
}
