namespace QuranCircles.BS.Features.Files;

public sealed class ImageProcessingOptions
{
    public int MaxSide { get; init; }
    public int Quality { get; init; }
    public bool Lossless { get; init; }
}
