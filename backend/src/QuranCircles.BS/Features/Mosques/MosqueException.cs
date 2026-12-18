namespace QuranCircles.BS.Features.Mosques;

public sealed class MosqueException(MosqueError error, string? safeTitle = null) : Exception
{
    public MosqueError Error { get; } = error;
    public string? SafeTitle { get; } = safeTitle;
}
