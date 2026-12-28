namespace QuranCircles.BS.Features.Files;

public enum ImageError { Invalid, TooLarge, Unsupported, Conflict, Missing, ScanUnavailable }

public sealed class ImageException(ImageError error = ImageError.Invalid) : Exception
{
    public ImageError Error { get; } = error;
}
