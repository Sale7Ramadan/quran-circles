using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Examinations;
using QuranCircles.Data.Features.Examinations.Models;
using QuranCircles.Data.Features.Guardians;

namespace QuranCircles.BS.Features.Examinations;

public sealed class ExaminationReadService(IExaminationRepository records, IGuardianRepository guardians, EducationAccess access)
{
    public async Task<ExaminationListResponse> ListAsync(Guid mosqueId, Guid studentId,
        int page, int size, Guid? enrollmentId, string? from, string? to, short? result, CancellationToken ct)
    {
        var reader = access.Reader("SuperAdmin", "MosqueAdmin", "Teacher");
        var filter = Filter(page, size, enrollmentId, from, to, result);
        if (!await records.HasReadContextAsync(reader, mosqueId, studentId, ct)) throw new EducationException(EducationError.Missing);
        return ExaminationMapping.List(await records.ListAsync(reader, mosqueId, studentId, filter, ct), page, size);
    }

    public async Task<ExaminationDetails> GetAsync(Guid mosqueId, Guid studentId, Guid id, CancellationToken ct) =>
        ExaminationMapping.Details(await records.GetAsync(access.Reader("SuperAdmin", "MosqueAdmin", "Teacher"),
            mosqueId, studentId, id, false, ct) ?? throw new EducationException(EducationError.Missing));

    public async Task<ExaminationListResponse> OwnListAsync(int page, int size, Guid? enrollmentId,
        string? from, string? to, short? result, CancellationToken ct)
    {
        var reader = access.Reader("Student");
        var filter = Filter(page, size, enrollmentId, from, to, result);
        var id = await records.OwnStudentIdAsync(reader.UserId, ct) ?? throw new EducationException(EducationError.Missing);
        return ExaminationMapping.List(await records.ListAsync(reader, null, id, filter, ct), page, size);
    }

    public async Task<ExaminationDetails> OwnGetAsync(Guid id, CancellationToken ct)
    {
        var reader = access.Reader("Student");
        var studentId = await records.OwnStudentIdAsync(reader.UserId, ct) ?? throw new EducationException(EducationError.Missing);
        return ExaminationMapping.Details(await records.GetAsync(reader, null, studentId, id, false, ct)
            ?? throw new EducationException(EducationError.Missing));
    }

    public async Task<ExaminationListResponse> ChildListAsync(Guid studentId, int page, int size,
        Guid? enrollmentId, string? from, string? to, short? result, CancellationToken ct)
    {
        var reader = access.Reader("Guardian");
        var filter = Filter(page, size, enrollmentId, from, to, result);
        if (await guardians.OwnChildAsync(reader.UserId, studentId, ct) == null) throw new EducationException(EducationError.Missing);
        return ExaminationMapping.List(await records.ListAsync(reader, null, studentId, filter, ct), page, size);
    }

    public async Task<ExaminationDetails> ChildGetAsync(Guid studentId, Guid id, CancellationToken ct)
    {
        var reader = access.Reader("Guardian");
        if (await guardians.OwnChildAsync(reader.UserId, studentId, ct) == null) throw new EducationException(EducationError.Missing);
        return ExaminationMapping.Details(await records.GetAsync(reader, null, studentId, id, false, ct)
            ?? throw new EducationException(EducationError.Missing));
    }

    internal static ExaminationFilter Filter(int page, int size, Guid? enrollmentId, string? from, string? to, short? result)
    {
        var education = EducationAccess.Filter(page, size, enrollmentId, from, to);
        ExaminationResult? parsed = null;
        if (result.HasValue)
        {
            if (result is not (1 or 2)) throw new EducationException(EducationError.InvalidInput);
            parsed = (ExaminationResult)result.Value;
        }
        return new(education.Page, education.PageSize, education.EnrollmentId, education.FromDate, education.ToDate, parsed);
    }
}
