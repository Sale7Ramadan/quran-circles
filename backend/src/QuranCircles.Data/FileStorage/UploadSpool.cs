namespace QuranCircles.Data.FileStorage;

// Seekable scratch space for validation. Never return a path supplied by a client.
public sealed class UploadSpool(LocalFileStorage storage)
{
    public FileStream Create()
    {
        var path = storage.Resolve($"temp/uploads/{Guid.NewGuid():N}.part");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None,
            65536, FileOptions.Asynchronous | FileOptions.DeleteOnClose);
    }
}
