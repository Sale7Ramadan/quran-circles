using Microsoft.Extensions.Logging;
using QuranCircles.Data.FileStorage;
using QuranCircles.Data.Persistence;

namespace QuranCircles.BS.Features.Files;

public sealed class ImageService(IFileStorage storage, FileUploadOptions limits,
    IUnitOfWork work, ILogger<ImageService> logger)
{
    internal const string Logos = "mosques/logos";
    internal const string Photos = "teachers/photos";

    internal Stream OpenRead(string folder, string? key)
    {
        if (key == null) throw new ImageException(ImageError.Missing);
        if (!key.StartsWith(folder + "/", StringComparison.Ordinal))
            throw new ImageException(ImageError.Missing);
        try { return storage.OpenRead(key); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            logger.LogWarning("Missing or inaccessible image in {Folder}.", folder);
            throw new ImageException(ImageError.Missing);
        }
    }

    // No DB lock while scanning, decoding or writing the new immutable file.
    internal const string Categories = "library/categories";
    internal const string Covers = "library/covers";
    internal const string Educational = "library/images";

    internal async Task<(string Key, long Size)> UploadAsync(string folder, UploadedFile file, CancellationToken ct)
    {
        int max = folder == Educational ? limits.MaxEducationalImageBytes : limits.MaxImageBytes;
        var bytes = await FileValidator.ReadImageAsync(file, max, ct);
        await LocalMalwareScanner.CheckAsync(bytes, ct);
        ct.ThrowIfCancellationRequested();
        var options = folder switch
        {
            Logos => limits.MosqueLogo,
            Photos => limits.TeacherPhoto,
            Categories or Covers => limits.LibraryCover,
            Educational => limits.LibraryImage,
            _ => throw new ArgumentException(nameof(folder))
        };
        using var processed = ImageProcessor.Process(bytes, limits, options);
        return (await storage.SaveAsync(folder, "webp", processed, ct), processed.Length);
    }

    internal async Task<T> ChangeAsync<T>(string folder, UploadedFile? file,
        Func<string?, Task<(T Details, string? Previous)>> update,
        Func<string, CancellationToken, Task<bool>> isReferenced, CancellationToken ct)
    {
        var key = file == null ? null : (await UploadAsync(folder, file, ct)).Key;
        bool commitPossible = false;
        try
        {
            var saved = await work.ExecuteAsync(async () =>
            {
                var change = await update(key);
                // ExecuteAsync can now reach CommitAsync. A lost acknowledgement is not a rollback.
                commitPossible = true;
                return change;
            }, ct);

            if (saved.Previous is { } old && old.StartsWith(folder + "/", StringComparison.Ordinal))
            {
                try
                {
                    if (!await isReferenced(old, CancellationToken.None)) storage.Delete(old);
                }
                catch (Exception)
                {
                    logger.LogWarning("Old image retained for maintenance in {Folder}.", folder);
                }
            }
            return saved.Details;
        }
        catch (Exception ex)
        {
            if (key != null && !commitPossible)
            {
                try { storage.Delete(key); }
                catch (Exception) { logger.LogWarning("Unlinked image retained in {Folder}.", folder); }
            }
            if (commitPossible) logger.LogWarning("Verify image reference before cleanup in {Folder}.", folder);
            if (ex is ConcurrencyConflictException or ConstraintConflictException)
                throw new ImageException(ImageError.Conflict);
            throw;
        }
    }
}
