using QuranCircles.Data.FileStorage;

namespace QuranCircles.BS.Features.Files;

public sealed class LibraryUpload(UploadSpool spool, FileUploadOptions limits)
{
    // Bound the actual multipart section, including when no Content-Length was sent.
    public async Task<FileStream> StageAsync(Stream source, bool audio, CancellationToken ct)
    {
        int max = audio ? limits.MaxAudioBytes : limits.MaxEducationalImageBytes;
        var target = spool.Create();
        try
        {
            byte[] buffer = new byte[65536];
            int count;
            while ((count = await source.ReadAsync(buffer, ct)) > 0)
            {
                if (target.Position + count > max) throw new ImageException(ImageError.TooLarge);
                await target.WriteAsync(buffer.AsMemory(0, count), ct);
            }
            if (target.Position == 0) throw new ImageException(ImageError.Unsupported);
            await target.FlushAsync(ct);
            target.Position = 0;
            return target;
        }
        catch
        {
            await target.DisposeAsync();
            throw;
        }
    }
}
