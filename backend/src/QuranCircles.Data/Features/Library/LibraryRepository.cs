using Microsoft.EntityFrameworkCore;
using QuranCircles.Data.Features.Library.Models;
using QuranCircles.Data.Persistence;

namespace QuranCircles.Data.Features.Library;

internal sealed partial class LibraryRepository(QuranCirclesDbContext db) : ILibraryRepository
{
    private IQueryable<EducationalContent> PublicContents() =>
        db.EducationalContents.AsNoTracking()
            .Where(x => x.IsPublished && x.Category.IsActive);

    public Task<EducationalContent?> GetPublicContentAsync(Guid id, CancellationToken ct) =>
        PublicContents().SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<ContentPage> GetPublicContentsAsync(ContentFilter filter, CancellationToken ct) =>
        PageAsync(PublicContents(), filter, ct);

    private IQueryable<EducationalSection> PublicSections()
    {
        var visible = PublicContents();
        return db.EducationalSections.AsNoTracking().Include(x => x.Attachments)
            .Where(section => visible.Any(content => content.Id == section.ContentId));
    }

    public Task<List<EducationalSection>> GetPublicSectionsAsync(Guid contentId, CancellationToken ct) =>
        OrderedSections(PublicSections(), contentId).ToListAsync(ct);

    public Task<EducationalSection?> GetPublicSectionAsync(Guid id, CancellationToken ct) =>
        PublicSections().SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<List<EducationalCategory>> GetPublicCategoriesAsync(CancellationToken ct) =>
        Categories().Where(x => x.IsActive).ToListAsync(ct);

    public Task<bool> PublicCategoryExistsAsync(Guid id, CancellationToken ct) =>
        db.EducationalCategories.AnyAsync(x => x.Id == id && x.IsActive, ct);

    private IQueryable<EducationalCategory> Categories() =>
        db.EducationalCategories.AsNoTracking().OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id);

    public Task<List<EducationalCategory>> GetAdminCategoriesAsync(CancellationToken ct) =>
        Categories().ToListAsync(ct);

    public Task<ContentPage> GetAdminContentsAsync(ContentFilter filter, bool? published, CancellationToken ct)
    {
        var query = db.EducationalContents.AsNoTracking();
        if (published.HasValue) query = query.Where(x => x.IsPublished == published.Value);
        return PageAsync(query, filter, ct);
    }

    private static async Task<ContentPage> PageAsync(IQueryable<EducationalContent> query,
        ContentFilter filter, CancellationToken ct)
    {
        if (filter.CategoryId is Guid category) query = query.Where(x => x.CategoryId == category);
        if (filter.Search is { } term)
            query = query.Where(x => x.Title.Contains(term) ||
                (x.Description != null && x.Description.Contains(term)));

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToListAsync(ct);
        return new(items, total);
    }

    public Task<EducationalContent?> GetAdminContentAsync(Guid id, CancellationToken ct) =>
        db.EducationalContents.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<List<EducationalSection>> GetAdminSectionsAsync(Guid contentId, CancellationToken ct) =>
        OrderedSections(db.EducationalSections.AsNoTracking().Include(x => x.Attachments), contentId).ToListAsync(ct);

    private static IQueryable<EducationalSection> OrderedSections(IQueryable<EducationalSection> sections,
        Guid contentId) => sections.Where(x => x.ContentId == contentId)
            .OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id);

    public Task<EducationalCategory?> LockCategoryAsync(Guid id, CancellationToken ct) =>
        db.EducationalCategories.FromSql($"""
            SELECT *, xmin FROM "EducationalCategories" WHERE "Id" = {id} FOR UPDATE
            """).SingleOrDefaultAsync(ct);

    public Task<EducationalContent?> LockContentAsync(Guid id, CancellationToken ct) =>
        db.EducationalContents.FromSql($"""
            SELECT *, xmin FROM "EducationalContents" WHERE "Id" = {id} FOR UPDATE
            """).SingleOrDefaultAsync(ct);

    public Task<EducationalSection?> EditableSectionAsync(Guid id, CancellationToken ct) =>
        db.EducationalSections.Include(x => x.Attachments).SingleOrDefaultAsync(x => x.Id == id, ct);

    public Task<Guid?> SectionParentAsync(Guid id, CancellationToken ct) =>
        db.EducationalSections.Where(x => x.Id == id).Select(x => (Guid?)x.ContentId).SingleOrDefaultAsync(ct);

    // All section writers take the parent lock first, including reorder and content deletion.
    public Task<List<EducationalSection>> EditableSectionsAsync(Guid contentId, CancellationToken ct) =>
        OrderedSections(db.EducationalSections, contentId).ToListAsync(ct);

    public void Add(EducationalCategory category) => db.EducationalCategories.Add(category);
    public void Add(EducationalContent content) => db.EducationalContents.Add(content);
    public void Add(EducationalSection section) => db.EducationalSections.Add(section);
    public void Remove(EducationalCategory category) => db.EducationalCategories.Remove(category);
    public void Remove(EducationalContent content) => db.EducationalContents.Remove(content);
    public void Remove(EducationalSection section) => db.EducationalSections.Remove(section);
}
