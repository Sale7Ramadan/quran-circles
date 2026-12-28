namespace QuranCircles.BS.Features.Files;

public sealed class FileUploadOptions
{
    public int MaxImageBytes { get; init; } = 5 * 1024 * 1024;
    public int MaxConcurrentUploads { get; init; } = 2;
    public int MaxSourceDimension { get; init; } = 4096;
    public int MaxSourcePixels { get; init; } = 16_000_000;
    public ImageProcessingOptions MosqueLogo { get; init; } = new() { MaxSide = 512, Lossless = true };
    public ImageProcessingOptions TeacherPhoto { get; init; } = new() { MaxSide = 768, Quality = 85 };
}
