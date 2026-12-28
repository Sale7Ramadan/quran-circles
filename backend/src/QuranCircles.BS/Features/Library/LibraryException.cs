namespace QuranCircles.BS.Features.Library;

public enum LibraryError { Invalid, NotFound, Conflict }

public sealed class LibraryException(LibraryError error, string title) : Exception(title)
{
    public LibraryError Error { get; } = error;
}
