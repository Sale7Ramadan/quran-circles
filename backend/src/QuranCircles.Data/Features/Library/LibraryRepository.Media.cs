using Microsoft.EntityFrameworkCore;

namespace QuranCircles.Data.Features.Library;

internal sealed partial class LibraryRepository
{
    public Task<EducationalCategory?> CategoryAsync(Guid id, CancellationToken ct) =>
        db.EducationalCategories.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, ct);

    public Task<string?> PublicCategoryImageAsync(Guid id, CancellationToken ct) =>
        db.EducationalCategories.Where(c => c.Id == id && c.IsActive).Select(c => c.ImagePath).SingleOrDefaultAsync(ct);

    public Task<EducationalAttachment?> PublicAttachmentAsync(Guid id, CancellationToken ct)
    {
        var visible = PublicSections();
        return db.EducationalAttachments.AsNoTracking().SingleOrDefaultAsync(
            a => a.Id == id && visible.Any(s => s.Id == a.SectionId), ct);
    }

    public Task<EducationalAttachment?> AttachmentAsync(Guid id, CancellationToken ct) =>
        db.EducationalAttachments.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id, ct);

    public Task<EducationalAttachment?> ByUploadAsync(Guid uploadId, CancellationToken ct) =>
        db.EducationalAttachments.AsNoTracking().SingleOrDefaultAsync(a => a.UploadId == uploadId, ct);

    public Task<uint?> SectionVersionAsync(Guid sectionId, CancellationToken ct) =>
        db.EducationalSections.Where(x => x.Id == sectionId).Select(x => (uint?)x.Version).SingleOrDefaultAsync(ct);

    public Task<List<string>> AttachmentKeysAsync(Guid contentId, CancellationToken ct) =>
        (from a in db.EducationalAttachments
         join s in db.EducationalSections on a.SectionId equals s.Id
         where s.ContentId == contentId
         select a.FilePath).ToListAsync(ct);

    public Task<List<string>> ReferencedKeysAsync(string[] keys, CancellationToken ct) =>
        db.EducationalAttachments.Select(x => x.FilePath)
            .Concat(db.EducationalCategories.Where(x => x.ImagePath != null).Select(x => x.ImagePath!))
            .Concat(db.EducationalContents.Where(x => x.CoverImagePath != null).Select(x => x.CoverImagePath!))
            .Concat(db.Mosques.Where(x => x.LogoPath != null).Select(x => x.LogoPath!))
            .Concat(db.Teachers.Where(x => x.ProfileImagePath != null).Select(x => x.ProfileImagePath!))
            .Where(key => keys.Contains(key)).ToListAsync(ct);

    public void Add(EducationalAttachment item) => db.EducationalAttachments.Add(item);
    public void Remove(EducationalAttachment item) => db.EducationalAttachments.Remove(item);
}
