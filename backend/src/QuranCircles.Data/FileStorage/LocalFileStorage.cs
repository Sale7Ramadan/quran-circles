using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace QuranCircles.Data.FileStorage;

public sealed class LocalFileStorage(FileStorageOptions options, ILogger<LocalFileStorage> logger) : IFileStorage
{
    // Both directory segments and the extension come from the server, never the HTTP filename.
    internal string Resolve(string key)
    {
        if (!Regex.IsMatch(key, @"\A[a-z]{1,32}/[a-z]{1,32}/[0-9a-f]{32}\.[a-z0-9]{1,8}\z"))
            throw new InvalidDataException("Invalid storage key.");

        var path = options.RootPath;
        RejectLink(path);
        foreach (var segment in key.Split('/'))
        {
            path = Path.Combine(path, segment);
            RejectLink(path);
        }
        return path;
    }

    private static void RejectLink(string path)
    {
        if (new FileInfo(path).LinkTarget != null || new DirectoryInfo(path).LinkTarget != null)
            throw new IOException("Links are not supported in storage.");
    }

    public async Task<string> SaveAsync(string folder, string extension, Stream content, CancellationToken ct)
    {
        string id = Guid.NewGuid().ToString("N");
        string key = $"{folder}/{id}.{extension}";
        string final = Resolve(key);
        string temporary = Resolve($"temp/uploads/{id}.part");
        Directory.CreateDirectory(Path.GetDirectoryName(temporary)!);
        Directory.CreateDirectory(Path.GetDirectoryName(final)!);
        try
        {
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 65536, FileOptions.Asynchronous))
                await content.CopyToAsync(output, ct);
            ct.ThrowIfCancellationRequested();
            File.Move(temporary, final);
            return key;
        }
        finally { TryClear(temporary); }
    }

    public Stream OpenRead(string key) => new FileStream(Resolve(key), FileMode.Open, FileAccess.Read,
        FileShare.Read | FileShare.Delete, 65536, FileOptions.Asynchronous);

    public void Delete(string key) => File.Delete(Resolve(key));
    public bool Exists(string key) => File.Exists(Resolve(key));

    public void ClearInterruptedUploads()
    {
        var directory = Path.GetDirectoryName(Resolve($"temp/uploads/{Guid.Empty:N}.part"))!;
        if (!Directory.Exists(directory)) return;
        foreach (var path in Directory.EnumerateFiles(directory, "*.part"))
            if (Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "N", out _))
                TryClear(path);
    }

    private void TryClear(string path)
    {
        try
        {
            RejectLink(path);
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("An interrupted upload needs cleanup.");
        }
    }
}
