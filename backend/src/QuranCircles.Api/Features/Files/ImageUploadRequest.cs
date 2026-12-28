using QuranCircles.BS.Features.Files;

namespace QuranCircles.Api.Features.Files;

public sealed class ImageUploadRequest
{
    public const int RequestLimit = 11 * 1024 * 1024;
    public const string Policy = "image-uploads";
    public required IFormFile File { get; init; }

    public async Task<T> ReadAsync<T>(IFormCollection form, Func<UploadedFile, Task<T>> action)
    {
        if (form.Files.Count != 1 || File == null) throw new ImageException();
        await using var stream = File.OpenReadStream();
        return await action(new UploadedFile(File.FileName, File.ContentType, File.Length, stream));
    }
}
