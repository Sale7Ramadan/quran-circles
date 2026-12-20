using QuranCircles.BS.Features.Education;
using QuranCircles.Data.Features.Guardians;
using QuranCircles.Data.Features.Recitations;

namespace QuranCircles.BS.Features.Recitations;

public sealed class RecitationReadService(IRecitationRepository records, IGuardianRepository guardians, EducationAccess access)
{
    public async Task<RecitationListResponse> ListAsync(Guid mosqueId, Guid studentId,
        int page, int size, Guid? enrollmentId, string? from, string? to, CancellationToken ct)
    {
        var reader = access.Reader("SuperAdmin", "MosqueAdmin", "Teacher");
        var filter = EducationAccess.Filter(page, size, enrollmentId, from, to);
        if (!await records.HasReadContextAsync(reader, mosqueId, studentId, ct)) throw new EducationException(EducationError.Missing);
        return RecitationMapping.List(await records.ListAsync(reader, mosqueId, studentId, filter, ct), page, size);
    }

    public async Task<RecitationDetails> GetAsync(Guid mosqueId, Guid studentId, Guid id, CancellationToken ct) =>
        RecitationMapping.Details(await records.GetAsync(access.Reader("SuperAdmin", "MosqueAdmin", "Teacher"),
            mosqueId, studentId, id, false, ct) ?? throw new EducationException(EducationError.Missing));

    public async Task<RecitationListResponse> OwnListAsync(int page, int size, Guid? enrollmentId,
        string? from, string? to, CancellationToken ct)
    {
        var reader = access.Reader("Student");
        var filter = EducationAccess.Filter(page, size, enrollmentId, from, to);
        var id = await records.OwnStudentIdAsync(reader.UserId, ct) ?? throw new EducationException(EducationError.Missing);
        return RecitationMapping.List(await records.ListAsync(reader, null, id, filter, ct), page, size);
    }

    public async Task<RecitationDetails> OwnGetAsync(Guid id, CancellationToken ct)
    {
        var reader = access.Reader("Student");
        var studentId = await records.OwnStudentIdAsync(reader.UserId, ct) ?? throw new EducationException(EducationError.Missing);
        return RecitationMapping.Details(await records.GetAsync(reader, null, studentId, id, false, ct)
            ?? throw new EducationException(EducationError.Missing));
    }

    public async Task<RecitationListResponse> ChildListAsync(Guid studentId, int page, int size,
        Guid? enrollmentId, string? from, string? to, CancellationToken ct)
    {
        var reader = access.Reader("Guardian");
        var filter = EducationAccess.Filter(page, size, enrollmentId, from, to);
        if (await guardians.OwnChildAsync(reader.UserId, studentId, ct) == null) throw new EducationException(EducationError.Missing);
        return RecitationMapping.List(await records.ListAsync(reader, null, studentId, filter, ct), page, size);
    }

    public async Task<RecitationDetails> ChildGetAsync(Guid studentId, Guid id, CancellationToken ct)
    {
        var reader = access.Reader("Guardian");
        if (await guardians.OwnChildAsync(reader.UserId, studentId, ct) == null) throw new EducationException(EducationError.Missing);
        return RecitationMapping.Details(await records.GetAsync(reader, null, studentId, id, false, ct)
            ?? throw new EducationException(EducationError.Missing));
    }
}
