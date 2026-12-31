using QuranCircles.BS.Features.Audit.Models;
using System.Net;
using Microsoft.Extensions.Logging;
using QuranCircles.BS.Features.Files;
using QuranCircles.BS.Features.Library.Models;
using QuranCircles.Data.Features.Audit;
using QuranCircles.Data.Features.Library;

namespace QuranCircles.BS.Features.Library;

public sealed partial class LibraryService
{
    private const string AudioFolder = "library/audio";

    public async Task<MediaFile> PublicImageAsync(Guid id, bool cover, CancellationToken ct)
    {
        string? key = cover ? (await library.GetPublicContentAsync(id, ct))?.CoverImagePath
            : await library.PublicCategoryImageAsync(id, ct);
        return OpenImage(cover, key);
    }

    public async Task<MediaFile> AdminImageAsync(Guid id, bool cover, CancellationToken ct)
    {
        Admin();
        string? key = cover ? (await library.GetAdminContentAsync(id, ct))?.CoverImagePath
            : (await library.CategoryAsync(id, ct))?.ImagePath;
        return OpenImage(cover, key);
    }

    private MediaFile OpenImage(bool cover, string? key) =>
        new(images.OpenRead(cover ? ImageService.Covers : ImageService.Categories, key), "image/webp");

    public async Task<MediaFile> PublicFileAsync(Guid id, CancellationToken ct) =>
        Open(await library.PublicAttachmentAsync(id, ct) ?? throw Missing());

    public async Task<MediaFile> AdminFileAsync(Guid id, CancellationToken ct)
    {
        Admin();
        return Open(await library.AttachmentAsync(id, ct) ?? throw Missing());
    }

    private MediaFile Open(EducationalAttachment attachment)
    {
        var audio = attachment.FileType == AttachmentType.Audio;
        var folder = audio ? AudioFolder : ImageService.Educational;
        if (!attachment.FilePath.StartsWith(folder + "/", StringComparison.Ordinal)) throw Missing();
        try { return new(storage.OpenRead(attachment.FilePath), audio ? "audio/mpeg" : "image/webp"); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            logger.LogWarning("Missing or inaccessible educational attachment {Id}.", attachment.Id);
            throw Missing();
        }
    }

    public async Task ChangeImageAsync(Guid id, bool cover, uint version, UploadedFile? file, IPAddress? ip,
        CancellationToken ct)
    {
        Admin();
        uint? expected = cover ? (await library.GetAdminContentAsync(id, ct))?.Version
            : (await library.CategoryAsync(id, ct))?.Version;
        CheckVersion(version, expected ?? throw Missing());
        string? key = file == null ? null :
            (await images.UploadAsync(cover ? ImageService.Covers : ImageService.Categories, file, ct)).Key;
        await WriteMediaAsync(key, async (user, obsolete) =>
        {
            string? previous;
            if (cover)
            {
                var content = await LockContentAsync(id, version, ct);
                previous = content.CoverImagePath;
                content.CoverImagePath = key;
                Touch(content, user);
            }
            else
            {
                var category = await library.LockCategoryAsync(id, ct) ?? throw Missing();
                CheckVersion(version, category.Version);
                previous = category.ImagePath;
                category.ImagePath = key;
                category.UpdatedAt = Now;
            }
            if (previous != null) obsolete.Add(previous);
            Log(user, cover ? AuditAction.LibraryCoverChanged : AuditAction.LibraryCategoryImageChanged,
                cover ? nameof(EducationalContent) : nameof(EducationalCategory), id, ip,
                new ImageAudit(HasImage: previous != null), new ImageAudit(HasImage: key != null));
            return true;
        }, ct);
    }

    // Do not unlink a new file if the database may already have committed its reference.
    private async Task<T> WriteMediaAsync<T>(string? newKey, Func<Guid, List<string>, Task<T>> operation, CancellationToken ct)
    {
        List<string> obsolete = [];
        bool commitPossible = false;
        try
        {
            var result = await WriteAsync(async user =>
            {
                var value = await operation(user, obsolete);
                await work.SaveChangesAsync(ct);
                commitPossible = true;
                return value;
            }, ct);
            await CleanupAsync(obsolete);
            return result;
        }
        catch
        {
            if (newKey != null && !commitPossible) await CleanupAsync([newKey]);
            if (newKey != null && commitPossible) logger.LogWarning("Library commit uncertain. Check references before cleanup.");
            throw;
        }
    }

    private async Task CleanupAsync(List<string> obsolete)
    {
        if (obsolete.Count == 0) return;
        try
        {
            var used = (await library.ReferencedKeysAsync(obsolete.ToArray(), CancellationToken.None)).ToHashSet();
            foreach (var key in obsolete.Distinct())
            {
                if (!key.StartsWith("library/", StringComparison.Ordinal) || used.Contains(key)) continue;
                try { storage.Delete(key); }
                catch (Exception) { logger.LogWarning("Unreferenced library file retained for maintenance."); }
            }
        }
        catch (Exception) { logger.LogWarning("Cannot verify library file references. Cleanup deferred."); }
    }
}
