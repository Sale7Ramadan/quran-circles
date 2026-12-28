namespace QuranCircles.BS.Features.Files;

internal static class FileValidator
{
    // Only bounded, single-image uploads are buffered here. Audio will need streaming.
    public static async Task<byte[]> ReadImageAsync(UploadedFile file, int limit, CancellationToken ct)
    {
        if (file.Length <= 0) throw new ImageException();
        if (file.Length > limit) throw new ImageException(ImageError.TooLarge);
        string expected = Path.GetExtension(file.FileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => throw new ImageException(ImageError.Unsupported)
        };
        if (!string.Equals(expected, file.ContentType, StringComparison.OrdinalIgnoreCase))
            throw new ImageException(ImageError.Unsupported);

        byte[] bytes = new byte[(int)file.Length];
        try { await file.Content.ReadExactlyAsync(bytes, ct); }
        catch (EndOfStreamException) { throw new ImageException(); }
        if (await file.Content.ReadAsync(new byte[1], ct) != 0) throw new ImageException();

        bool matches = expected switch
        {
            "image/jpeg" => bytes.AsSpan().StartsWith(new byte[] { 0xff, 0xd8, 0xff }),
            "image/png" => bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            _ => bytes.Length >= 12 && bytes.AsSpan().StartsWith("RIFF"u8) && bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8)
        };
        if (!matches) throw new ImageException(ImageError.Unsupported);
        return bytes;
    }
}
