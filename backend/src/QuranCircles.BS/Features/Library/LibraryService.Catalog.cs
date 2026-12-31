using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using QuranCircles.BS.Features.Library.Models;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Library;

namespace QuranCircles.BS.Features.Library;

public sealed partial class LibraryService
{
    public Task<CategoryDetails> CreateCategoryAsync(string name, string? description, int order,
        IPAddress? ip, CancellationToken ct) => WriteAsync(async user =>
    {
        var category = new EducationalCategory
        {
            Id = Guid.NewGuid(), Name = Required(name, 150), Description = Text(description),
            IsActive = true, DisplayOrder = Order(order), CreatedAt = Now
        };
        library.Add(category);
        Log(user, AuditAction.LibraryCategoryCreated, nameof(EducationalCategory), category.Id, ip,
            null, Values(category));
        await work.SaveChangesAsync(ct);
        return category.Details();
    }, ct);

    public Task<CategoryDetails> PatchCategoryAsync(Guid id, uint version,
        IReadOnlyDictionary<string, object?> changes, IPAddress? ip, CancellationToken ct) => WriteAsync(async user =>
    {
        var category = await library.LockCategoryAsync(id, ct) ?? throw Missing();
        CheckVersion(version, category.Version);
        var before = Values(category);
        if (changes.Count == 0) throw Invalid();
        foreach (var (field, value) in changes)
        {
            switch (field)
            {
                case "name": category.Name = Required(value as string, 150); break;
                case "description": category.Description = Text(value as string); break;
                case "displayOrder" when value is int order: category.DisplayOrder = Order(order); break;
                case "isActive" when value is bool active: category.IsActive = active; break;
                default: throw Invalid();
            }
        }
        category.UpdatedAt = Now;
        Log(user, AuditAction.LibraryCategoryUpdated, nameof(EducationalCategory), id, ip, before, Values(category));
        await work.SaveChangesAsync(ct);
        return category.Details();
    }, ct);

    public Task DeleteCategoryAsync(Guid id, uint version, IPAddress? ip, CancellationToken ct) =>
        WriteMediaAsync(null, async (user, obsolete) =>
        {
            var category = await library.LockCategoryAsync(id, ct) ?? throw Missing();
            CheckVersion(version, category.Version);
            if (category.ImagePath != null) obsolete.Add(category.ImagePath);
            library.Remove(category);
            Log(user, AuditAction.LibraryCategoryDeleted, nameof(EducationalCategory), id, ip, Values(category), null);
            return true;
        }, ct);

    public Task<ContentDetails> CreateContentAsync(Guid categoryId, string title, string? description, int order,
        IPAddress? ip, CancellationToken ct) => WriteAsync(async user =>
    {
        if (await library.LockCategoryAsync(categoryId, ct) == null) throw Missing();
        var content = new EducationalContent
        {
            Id = Guid.NewGuid(), CategoryId = categoryId, Title = Required(title, 200),
            Description = Text(description), IsPublished = false, DisplayOrder = Order(order),
            CreatedAt = Now, CreatedByUserId = user
        };
        library.Add(content);
        Log(user, AuditAction.LibraryContentCreated, nameof(EducationalContent), content.Id, ip, null, Values(content));
        await work.SaveChangesAsync(ct);
        return content.Details();
    }, ct);

    public Task<ContentDetails> PatchContentAsync(Guid id, uint version, IReadOnlyDictionary<string, object?> changes,
        IPAddress? ip, CancellationToken ct) => WriteAsync(async user =>
    {
        if (changes.Count == 0) throw Invalid();
        if (changes.TryGetValue("categoryId", out var target) && target is Guid targetId &&
            await library.LockCategoryAsync(targetId, ct) == null) throw Missing();
        var content = await LockContentAsync(id, version, ct);
        var before = Values(content);
        foreach (var (field, value) in changes)
        {
            switch (field)
            {
                case "title": content.Title = Required(value as string, 200); break;
                case "description": content.Description = Text(value as string); break;
                case "displayOrder" when value is int order: content.DisplayOrder = Order(order); break;
                case "categoryId" when value is Guid categoryId: content.CategoryId = categoryId; break;
                default: throw Invalid();
            }
        }
        Touch(content, user);
        Log(user, AuditAction.LibraryContentUpdated, nameof(EducationalContent), id, ip, before, Values(content));
        await work.SaveChangesAsync(ct);
        return content.Details();
    }, ct);

    public Task<ContentDetails> SetPublicationAsync(Guid id, uint version, bool publish, IPAddress? ip,
        CancellationToken ct) => WriteAsync(async user =>
    {
        var content = await LockContentAsync(id, version, ct);
        if (content.IsPublished == publish) return content.Details();
        var before = Values(content);
        content.IsPublished = publish;
        Touch(content, user);
        Log(user, publish ? AuditAction.LibraryContentPublished : AuditAction.LibraryContentUnpublished,
            nameof(EducationalContent), id, ip, before, Values(content));
        await work.SaveChangesAsync(ct);
        return content.Details();
    }, ct);

    public Task DeleteContentAsync(Guid id, uint version, IPAddress? ip, CancellationToken ct) =>
        WriteMediaAsync(null, async (user, obsolete) =>
        {
            var content = await LockContentAsync(id, version, ct);
            if (content.CoverImagePath != null) obsolete.Add(content.CoverImagePath);
            obsolete.AddRange(await library.AttachmentKeysAsync(id, ct));
            library.Remove(content);
            Log(user, AuditAction.LibraryContentDeleted, nameof(EducationalContent), id, ip, Values(content), null);
            return true;
        }, ct);

    private async Task<EducationalContent> LockContentAsync(Guid id, uint version, CancellationToken ct)
    {
        var content = await library.LockContentAsync(id, ct) ?? throw Missing();
        CheckVersion(version, content.Version);
        return content;
    }

    private void Touch(EducationalContent content, Guid user)
    {
        content.UpdatedAt = Now;
        content.UpdatedByUserId = user;
    }

    private static CategoryAudit Values(EducationalCategory x) => new(x.Name, x.Description, x.DisplayOrder, x.IsActive);
    private static ContentAudit Values(EducationalContent x) => new(x.CategoryId, x.Title, x.Description, x.DisplayOrder, x.IsPublished);
}
