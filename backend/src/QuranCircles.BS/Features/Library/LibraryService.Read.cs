using QuranCircles.BS.Features.Library.Models;
using QuranCircles.Data.Features.Library.Models;

namespace QuranCircles.BS.Features.Library;

public sealed partial class LibraryService
{
    public async Task<PublicCategory[]> GetPublicCategoriesAsync(CancellationToken ct) =>
        (await library.GetPublicCategoriesAsync(ct)).Select(x => x.Public()).ToArray();

    public async Task<LibraryPage<PublicContent>> GetPublicContentsAsync(Guid? categoryId,
        string? search, int page, int pageSize, CancellationToken ct)
    {
        var filter = Filter(categoryId, search, page, pageSize);
        if (categoryId is Guid id && !await library.PublicCategoryExistsAsync(id, ct)) throw Missing();
        var result = await library.GetPublicContentsAsync(filter, ct);
        return new(result.Items.Select(x => x.Public()).ToArray(), page, pageSize, result.TotalCount);
    }

    public async Task<PublicContent> GetPublicContentAsync(Guid id, CancellationToken ct) =>
        (await library.GetPublicContentAsync(id, ct) ?? throw Missing()).Public();

    public async Task<PublicSection[]> GetPublicSectionsAsync(Guid contentId, CancellationToken ct)
    {
        if (await library.GetPublicContentAsync(contentId, ct) == null) throw Missing();
        return (await library.GetPublicSectionsAsync(contentId, ct)).Select(x => x.Public()).ToArray();
    }

    public async Task<PublicSection> GetPublicSectionAsync(Guid id, CancellationToken ct) =>
        (await library.GetPublicSectionAsync(id, ct) ?? throw Missing()).Public();

    public async Task<CategoryDetails[]> GetAdminCategoriesAsync(CancellationToken ct)
    {
        Admin();
        return (await library.GetAdminCategoriesAsync(ct)).Select(x => x.Details()).ToArray();
    }

    public async Task<LibraryPage<ContentDetails>> GetAdminContentsAsync(Guid? categoryId,
        string? search, int page, int pageSize, bool? published, CancellationToken ct)
    {
        Admin();
        var result = await library.GetAdminContentsAsync(Filter(categoryId, search, page, pageSize), published, ct);
        return new(result.Items.Select(x => x.Details()).ToArray(), page, pageSize, result.TotalCount);
    }

    public async Task<ContentDetails> GetAdminContentAsync(Guid id, CancellationToken ct)
    {
        Admin();
        return (await library.GetAdminContentAsync(id, ct) ?? throw Missing()).Details();
    }

    public async Task<SectionDetails[]> GetAdminSectionsAsync(Guid contentId, CancellationToken ct)
    {
        await GetAdminContentAsync(contentId, ct);
        return (await library.GetAdminSectionsAsync(contentId, ct)).Select(x => x.Details()).ToArray();
    }

    private static ContentFilter Filter(Guid? categoryId, string? search, int page, int pageSize)
    {
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue) throw Invalid();
        return new(categoryId, Text(search), page, pageSize);
    }
}
