namespace QuranCircles.BS.Features.Files;

public sealed class FileUploadOptions
{
    public int MaxImageBytes { get; init; } = 5 * 1024 * 1024;
    public int MaxEducationalImageBytes { get; init; } = 10 * 1024 * 1024;
    public int MaxAudioBytes { get; init; } = 30 * 1024 * 1024;
    public int MaxAudioMinutes { get; init; } = 30;
    public ImageProcessingOptions LibraryCover { get; init; } = new() { MaxSide = 1280, Quality = 85 };
    public ImageProcessingOptions LibraryImage { get; init; } = new() { MaxSide = 2048, Lossless = true };
    public int MaxConcurrentUploads { get; init; } = 2;
    public int MaxSourceDimension { get; init; } = 4096;
    public int MaxSourcePixels { get; init; } = 16_000_000;
    public ImageProcessingOptions MosqueLogo { get; init; } = new() { MaxSide = 512, Lossless = true };
    public ImageProcessingOptions TeacherPhoto { get; init; } = new() { MaxSide = 768, Quality = 85 };
}
