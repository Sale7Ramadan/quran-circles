using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using QuranCircles.BS.Features.Library.Models;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Library;

namespace QuranCircles.BS.Features.Library;

public sealed partial class LibraryService
{
    public Task<SectionDetails> CreateSectionAsync(Guid contentId, uint contentVersion, string title,
        string? body, int order, IPAddress? ip, CancellationToken ct) => WriteAsync(async user =>
    {
        var parent = await LockContentAsync(contentId, contentVersion, ct);
        var section = new EducationalSection
        {
            Id = Guid.NewGuid(), ContentId = contentId, Title = Required(title, 200),
            Body = Text(body), DisplayOrder = Order(order), CreatedAt = Now
        };
        library.Add(section);
        Touch(parent, user);
        Log(user, AuditAction.LibrarySectionCreated, nameof(EducationalSection), section.Id, ip, null, Values(section));
        await work.SaveChangesAsync(ct);
        return section.Details();
    }, ct);

    public Task<SectionDetails> PatchSectionAsync(Guid id, uint version, IReadOnlyDictionary<string, object?> changes,
        IPAddress? ip, CancellationToken ct) => WriteAsync(async user =>
    {
        var (parent, section) = await LockSectionAsync(id, version, ct);
        var before = Values(section);
        if (changes.Count == 0) throw Invalid();
        foreach (var (field, value) in changes)
        {
            switch (field)
            {
                case "title": section.Title = Required(value as string, 200); break;
                case "body": section.Body = Text(value as string); break;
                case "displayOrder" when value is int order: section.DisplayOrder = Order(order); break;
                default: throw Invalid();
            }
        }
        section.UpdatedAt = Now;
        Touch(parent, user);
        Log(user, AuditAction.LibrarySectionUpdated, nameof(EducationalSection), id, ip, before, Values(section));
        await work.SaveChangesAsync(ct);
        return section.Details();
    }, ct);

    public Task DeleteSectionAsync(Guid id, uint version, IPAddress? ip, CancellationToken ct) =>
        WriteMediaAsync(null, async (user, obsolete) =>
        {
            var (parent, section) = await LockSectionAsync(id, version, ct);
            obsolete.AddRange(section.Attachments.Select(x => x.FilePath));
            library.Remove(section);
            Touch(parent, user);
            Log(user, AuditAction.LibrarySectionDeleted, nameof(EducationalSection), id, ip, Values(section), null);
            return true;
        }, ct);

    public Task ReorderSectionsAsync(Guid contentId, uint contentVersion, Guid[] ids, IPAddress? ip,
        CancellationToken ct) => WriteAsync(async user =>
    {
        var parent = await LockContentAsync(contentId, contentVersion, ct);
        var sections = await library.EditableSectionsAsync(contentId, ct);
        var byId = sections.ToDictionary(x => x.Id);
        if (ids.Length == 0 || ids.Length != sections.Count || !byId.Keys.ToHashSet().SetEquals(ids))
            throw new LibraryException(LibraryError.Invalid, "أرسل كل أقسام الدرس مرة واحدة بالترتيب المطلوب.");

        var before = sections.Select(x => x.Id).ToArray();
        for (var index = 0; index < ids.Length; index++)
        {
            var section = byId[ids[index]];
            section.DisplayOrder = index + 1;
            section.UpdatedAt = Now;
        }
        Touch(parent, user);
        Log(user, AuditAction.LibrarySectionsReordered, nameof(EducationalContent), contentId, ip,
            new SectionsAudit(SectionIds: before), new SectionsAudit(SectionIds: ids));
        return true;
    }, ct);

    private async Task<(EducationalContent, EducationalSection)> LockSectionAsync(Guid id, uint version, CancellationToken ct)
    {
        var contentId = await library.SectionParentAsync(id, ct) ?? throw Missing();
        var parent = await library.LockContentAsync(contentId, ct) ?? throw Missing();
        var section = await library.EditableSectionAsync(id, ct) ?? throw Missing();
        CheckVersion(version, section.Version);
        return (parent, section);
    }

    private static SectionAudit Values(EducationalSection x) => new(x.ContentId, x.Title, x.Body, x.DisplayOrder);
}
