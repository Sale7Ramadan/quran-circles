using QuranCircles.Data.Features.Library.Models;

namespace QuranCircles.Data.Features.Library;

public interface ILibraryRepository
{
    Task<List<EducationalCategory>> GetPublicCategoriesAsync(CancellationToken ct);
    Task<bool> PublicCategoryExistsAsync(Guid id, CancellationToken ct);
    Task<ContentPage> GetPublicContentsAsync(ContentFilter filter, CancellationToken ct);
    Task<EducationalContent?> GetPublicContentAsync(Guid id, CancellationToken ct);
    Task<List<EducationalSection>> GetPublicSectionsAsync(Guid contentId, CancellationToken ct);
    Task<EducationalSection?> GetPublicSectionAsync(Guid id, CancellationToken ct);

    Task<List<EducationalCategory>> GetAdminCategoriesAsync(CancellationToken ct);
    Task<ContentPage> GetAdminContentsAsync(ContentFilter filter, bool? published, CancellationToken ct);
    Task<EducationalContent?> GetAdminContentAsync(Guid id, CancellationToken ct);
    Task<List<EducationalSection>> GetAdminSectionsAsync(Guid contentId, CancellationToken ct);

    Task<EducationalCategory?> LockCategoryAsync(Guid id, CancellationToken ct);
    Task<EducationalContent?> LockContentAsync(Guid id, CancellationToken ct);
    Task<EducationalSection?> EditableSectionAsync(Guid id, CancellationToken ct);
    Task<Guid?> SectionParentAsync(Guid id, CancellationToken ct);
    Task<List<EducationalSection>> EditableSectionsAsync(Guid contentId, CancellationToken ct);
    void Add(EducationalCategory category);
    void Add(EducationalContent content);
    void Add(EducationalSection section);
    void Remove(EducationalCategory category);
    void Remove(EducationalContent content);
    void Remove(EducationalSection section);
}
