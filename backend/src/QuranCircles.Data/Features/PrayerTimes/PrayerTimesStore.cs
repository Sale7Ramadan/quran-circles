using System.Text.Json;
using QuranCircles.Data.FileStorage;

namespace QuranCircles.Data.Features.PrayerTimes;

public sealed class PrayerTimesStore(LocalFileStorage storage)
{
    private static string SnapshotKey(string region) => region == "RA"
        ? "daily/prayers/50524159000000000000000000000000.json"
        : $"daily/prayers/{Convert.ToHexStringLower(System.Text.Encoding.ASCII.GetBytes(region)).PadRight(32, '0')}.json";

    public async Task<PrayerTimesSnapshot?> ReadAsync(string region, CancellationToken ct)
    {
        try
        {
            await using var input = storage.OpenRead(SnapshotKey(region));
            return await JsonSerializer.DeserializeAsync<PrayerTimesSnapshot>(input, cancellationToken: ct);
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
        catch (JsonException) { return null; }
    }

    public async Task WriteAsync(string region, PrayerTimesSnapshot snapshot, CancellationToken ct)
    {
        var path = storage.Resolve(SnapshotKey(region));
        var temporary = storage.Resolve($"temp/uploads/{Guid.NewGuid():N}.part");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        Directory.CreateDirectory(Path.GetDirectoryName(temporary)!);
        try
        {
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 4096, FileOptions.Asynchronous))
                await JsonSerializer.SerializeAsync(output, snapshot, cancellationToken: ct);
            ct.ThrowIfCancellationRequested();
            File.Move(temporary, path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }
}
