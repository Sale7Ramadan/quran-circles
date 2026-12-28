using QuranCircles.BS.Features.Library.Models;
using QuranCircles.Data.Features.Library;

namespace QuranCircles.BS.Features.Library;

internal static class LibraryMapping
{
    public static CategoryDetails Details(this EducationalCategory x) =>
        new(x.Id, x.Name, x.Description, x.DisplayOrder, x.IsActive, x.Version);

    public static ContentDetails Details(this EducationalContent x) =>
        new(x.Id, x.CategoryId, x.Title, x.Description, x.DisplayOrder, x.IsPublished, x.Version);

    public static SectionDetails Details(this EducationalSection x) =>
        new(x.Id, x.ContentId, x.Title, x.Body, x.DisplayOrder, x.Version);

    public static PublicCategory Public(this EducationalCategory x) =>
        new(x.Id, x.Name, x.Description, x.DisplayOrder);

    public static PublicContent Public(this EducationalContent x) =>
        new(x.Id, x.CategoryId, x.Title, x.Description, x.DisplayOrder);

    public static PublicSection Public(this EducationalSection x) =>
        new(x.Id, x.ContentId, x.Title, x.Body, x.DisplayOrder);
}
