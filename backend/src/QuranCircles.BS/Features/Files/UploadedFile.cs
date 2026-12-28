namespace QuranCircles.BS.Features.Files;

public sealed record UploadedFile(string FileName, string ContentType, long Length, Stream Content);
