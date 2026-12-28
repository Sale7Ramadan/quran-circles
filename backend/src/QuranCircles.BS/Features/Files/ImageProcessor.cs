using System.Buffers.Binary;
using SkiaSharp;

namespace QuranCircles.BS.Features.Files;

internal static class ImageProcessor
{
    public static Stream Process(byte[] content, FileUploadOptions limits, ImageProcessingOptions output)
    {
        using var data = SKData.CreateCopy(content);
        using var codec = SKCodec.Create(data) ?? throw new ImageException();
        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || info.Width > limits.MaxSourceDimension ||
            info.Height > limits.MaxSourceDimension || (long)info.Width * info.Height > limits.MaxSourcePixels)
            throw new ImageException();

        CheckContainer(codec.EncodedFormat, content);
        if (codec.FrameCount > 1) throw new ImageException();
        using var bitmap = new SKBitmap(new SKImageInfo(info.Width, info.Height,
            SKColorType.Rgba8888, SKAlphaType.Premul));
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
            throw new ImageException();

        // Apply camera orientation before stripping metadata. Always draw onto a new transparent surface.
        var origin = codec.EncodedOrigin;
        bool transpose = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        double scale = Math.Min(1d, (double)output.MaxSide / Math.Max(info.Width, info.Height));
        int width = Math.Max(1, (int)Math.Round(info.Width * scale));
        int height = Math.Max(1, (int)Math.Round(info.Height * scale));
        using var result = new SKBitmap(transpose ? height : width, transpose ? width : height);
        using (var canvas = new SKCanvas(result))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.Translate(result.Width / 2f, result.Height / 2f);
            switch (origin)
            {
                case SKEncodedOrigin.TopRight: canvas.Scale(-1, 1); break;
                case SKEncodedOrigin.BottomRight: canvas.RotateDegrees(180); break;
                case SKEncodedOrigin.BottomLeft: canvas.Scale(1, -1); break;
                case SKEncodedOrigin.LeftTop: canvas.RotateDegrees(90); canvas.Scale(1, -1); break;
                case SKEncodedOrigin.RightTop: canvas.RotateDegrees(90); break;
                case SKEncodedOrigin.RightBottom: canvas.RotateDegrees(90); canvas.Scale(-1, 1); break;
                case SKEncodedOrigin.LeftBottom: canvas.RotateDegrees(-90); break;
            }
            using var image = SKImage.FromBitmap(bitmap);
            canvas.DrawImage(image, SKRect.Create(-width / 2f, -height / 2f, width, height),
                new SKSamplingOptions(SKFilterMode.Linear));
        }
        using var encoded = result.Encode(SKEncodedImageFormat.Webp, output.Lossless ? 100 : output.Quality)
            ?? throw new ImageException();
        return new MemoryStream(encoded.ToArray(), writable: false);
    }

    private static void CheckContainer(SKEncodedImageFormat format, ReadOnlySpan<byte> bytes)
    {
        switch (format)
        {
            case SKEncodedImageFormat.Jpeg when bytes.EndsWith(new byte[] { 0xff, 0xd9 }):
                return;
            case SKEncodedImageFormat.Webp when bytes.Length >= 21 &&
                BinaryPrimitives.ReadUInt32LittleEndian(bytes[4..]) == bytes.Length - 8:
                if (bytes[12..16].SequenceEqual("VP8X"u8) && (bytes[20] & 2) != 0)
                    throw new ImageException();
                return;
            case SKEncodedImageFormat.Png:
                // Some decoders expose only the first frame of APNG.
                bytes = bytes[8..];
                while (bytes.Length >= 12)
                {
                    uint length = BinaryPrimitives.ReadUInt32BigEndian(bytes);
                    if (length > bytes.Length - 12 || bytes[4..8].SequenceEqual("acTL"u8)) break;
                    if (bytes[4..8].SequenceEqual("IEND"u8) && length == 0 && bytes.Length == 12) return;
                    bytes = bytes[(12 + (int)length)..];
                }
                break;
        }
        throw new ImageException();
    }
}
