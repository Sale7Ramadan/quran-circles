namespace QuranCircles.Data.FileStorage;

public interface IFileStorage
{
    Task<string> SaveAsync(string folder, string extension, Stream content, CancellationToken ct);
    Stream OpenRead(string key);
    void Delete(string key);
    bool Exists(string key);
}
