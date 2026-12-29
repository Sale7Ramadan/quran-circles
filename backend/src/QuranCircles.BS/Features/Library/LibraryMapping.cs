using QuranCircles.BS.Features.Library.Models;
using QuranCircles.Data.Features.Library;

namespace QuranCircles.BS.Features.Library;

internal static class LibraryMapping
{
    public static CategoryDetails Details(this EducationalCategory x) =>
        new(x.Id, x.Name, x.Description, x.DisplayOrder, x.IsActive, x.Version, x.ImagePath != null);

    public static ContentDetails Details(this EducationalContent x) =>
        new(x.Id, x.CategoryId, x.Title, x.Description, x.DisplayOrder, x.IsPublished, x.Version, x.CoverImagePath != null);

    public static SectionDetails Details(this EducationalSection x) =>
        new(x.Id, x.ContentId, x.Title, x.Body, x.DisplayOrder, x.Version, Files(x));

    public static PublicCategory Public(this EducationalCategory x) =>
        new(x.Id, x.Name, x.Description, x.DisplayOrder, x.ImagePath != null);

    public static PublicContent Public(this EducationalContent x) =>
        new(x.Id, x.CategoryId, x.Title, x.Description, x.DisplayOrder, x.CoverImagePath != null);

    public static PublicSection Public(this EducationalSection x) =>
        new(x.Id, x.ContentId, x.Title, x.Body, x.DisplayOrder, Files(x));

    public static AttachmentDetails Details(this EducationalAttachment x) =>
        new(x.Id, x.SectionId, x.FileType == AttachmentType.Audio ? "audio" : "image", x.FileSizeBytes, x.DisplayOrder);

    private static AttachmentDetails[] Files(EducationalSection section) =>
        section.Attachments.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id).Select(x => x.Details()).ToArray();
}
