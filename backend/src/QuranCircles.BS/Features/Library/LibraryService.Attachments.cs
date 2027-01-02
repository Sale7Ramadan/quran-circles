using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using System.Security.Cryptography;
using QuranCircles.BS.Features.Files;
using QuranCircles.BS.Features.Library.Models;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Library;

namespace QuranCircles.BS.Features.Library;

public sealed partial class LibraryService
{
    public async Task EnsureUploadAllowedAsync(Guid sectionId, Guid uploadId, CancellationToken ct)
    {
        Admin();
        if (uploadId == Guid.Empty) throw Invalid();
        if (await library.SectionParentAsync(sectionId, ct) == null) throw Missing();
    }

    public async Task<UploadResult> UploadAsync(Guid sectionId, Guid uploadId, uint version, UploadedFile file,
        IPAddress? ip, CancellationToken ct)
    {
        await EnsureUploadAllowedAsync(sectionId, uploadId, ct);
        var hash = await SHA256.HashDataAsync(file.Content, ct);
        file.Content.Position = 0;
        // A lost response means that this upload may itself have changed the version.
        var currentVersion = await library.SectionVersionAsync(sectionId, ct) ?? throw Missing();
        var existing = await library.ByUploadAsync(uploadId, ct);
        if (existing != null) return await ReplayAsync(existing, sectionId, hash, ct);
        CheckVersion(version, currentVersion);

        var item = new EducationalAttachment
        {
            Id = Guid.NewGuid(), SectionId = sectionId, UploadId = uploadId,
            OriginalSha256 = hash, CreatedAt = Now
        };
        if (Path.GetExtension(file.FileName).Equals(".mp3", StringComparison.OrdinalIgnoreCase))
        {
            if (file.Content is not FileStream audio || !file.ContentType.Equals("audio/mpeg", StringComparison.OrdinalIgnoreCase))
                throw new ImageException(ImageError.Unsupported);
            item.FileType = AttachmentType.Audio;
                item.FileSizeBytes = await AudioProcessor.PrepareAsync(audio, limits.MaxAudioMinutes, ct);
            item.FilePath = await storage.SaveAsync(AudioFolder, "mp3", audio, ct);
        }
        else
        {
            item.FileType = AttachmentType.Image;
            (item.FilePath, item.FileSizeBytes) = await images.UploadAsync(ImageService.Educational, file, ct);
        }

        try
        {
            return await WriteMediaAsync(item.FilePath, async (user, _) =>
            {
                var (parent, section) = await LockSectionAsync(sectionId, version, ct);
                item.DisplayOrder = section.Attachments.Select(x => x.DisplayOrder).DefaultIfEmpty(0).Max() + 1;
                library.Add(item);
                section.UpdatedAt = Now;
                Touch(parent, user);
                Log(user, AuditAction.LibraryAttachmentCreated, nameof(EducationalAttachment), item.Id, ip,
                    null, Snapshot(item));
                await work.SaveChangesAsync(ct);
                return new UploadResult(item.Details(), true, section.Version);
            }, ct);
        }
        catch (LibraryException error) when (error.Error == LibraryError.Conflict)
        {
            // Either the locked section changed or another request won the unique index.
            existing = await library.ByUploadAsync(uploadId, ct);
            if (existing == null) throw;
            return await ReplayAsync(existing, sectionId, hash, ct);
        }
    }

    private async Task<UploadResult> ReplayAsync(EducationalAttachment item, Guid sectionId, byte[] hash, CancellationToken ct)
    {
        if (item.SectionId != sectionId || !hash.AsSpan().SequenceEqual(item.OriginalSha256))
            throw new LibraryException(LibraryError.Conflict, "معرّف الرفع مستخدم لقسم أو ملف مختلف.");
        return new(item.Details(), false, await library.SectionVersionAsync(sectionId, ct) ?? throw Missing());
    }

    public Task DeleteAttachmentAsync(Guid id, uint version, IPAddress? ip, CancellationToken ct) =>
        WriteMediaAsync(null, async (user, obsolete) =>
        {
            var attachment = await library.AttachmentAsync(id, ct) ?? throw Missing();
            var (parent, section) = await LockSectionAsync(attachment.SectionId, version, ct);
            var item = section.Attachments.SingleOrDefault(x => x.Id == id) ?? throw Missing();
            obsolete.Add(item.FilePath);
            library.Remove(item);
            section.UpdatedAt = Now;
            Touch(parent, user);
            Log(user, AuditAction.LibraryAttachmentDeleted, nameof(EducationalAttachment), id, ip, Snapshot(item), null);
            return true;
        }, ct);

    public Task ReorderAttachmentsAsync(Guid sectionId, uint version, Guid[] ids, IPAddress? ip, CancellationToken ct) =>
        WriteAsync(async user =>
        {
            var (parent, section) = await LockSectionAsync(sectionId, version, ct);
            var items = section.Attachments.ToDictionary(x => x.Id);
            if (ids.Length == 0 || ids.Length != items.Count || !items.Keys.ToHashSet().SetEquals(ids))
                throw new LibraryException(LibraryError.Invalid, "أرسل كل مرفقات القسم مرة واحدة.");
            var before = section.Attachments.OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id).Select(x => x.Id).ToArray();
            for (int i = 0; i < ids.Length; i++) items[ids[i]].DisplayOrder = i + 1;
            section.UpdatedAt = Now;
            Touch(parent, user);
            Log(user, AuditAction.LibraryAttachmentsReordered, nameof(EducationalSection), sectionId, ip,
                new AttachmentsAudit(AttachmentIds: before), new AttachmentsAudit(AttachmentIds: ids));
            return true;
        }, ct);

    private static AttachmentAudit Snapshot(EducationalAttachment item) =>
        new(item.Id, item.SectionId, item.Details().FileType, item.FileSizeBytes, item.DisplayOrder);
}
