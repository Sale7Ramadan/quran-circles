using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using QuranCircles.BS.Features.Files;
using QuranCircles.Data.FileStorage;

namespace QuranCircles.Api.Features.Files;

internal static class ImageRegistration
{
    public static void AddImages(this WebApplicationBuilder builder)
    {
        var settings = builder.Configuration.GetSection("FileUpload").Get<FileUploadOptions>() ?? new();
        if (settings.MaxImageBytes is <= 0 or > ImageUploadRequest.RequestLimit ||
            settings.MaxEducationalImageBytes is <= 0 or > 10 * 1024 * 1024 ||
            settings.MaxAudioBytes is <= 0 or > 30 * 1024 * 1024 ||
            settings.MaxAudioMinutes is <= 0 or > 30 ||
            settings.LibraryCover is not { Lossless: false, MaxSide: > 0 and <= 1280, Quality: > 0 and < 100 } ||
            settings.LibraryImage is not { Lossless: true, MaxSide: > 0 and <= 2048 } ||
            settings.MaxConcurrentUploads is < 1 or > 2 ||
            settings.MaxSourceDimension is < 1 or > 4096 || settings.MaxSourcePixels is < 1 or > 16_000_000 ||
            settings.MosqueLogo is not { Lossless: true, MaxSide: > 0 and <= 512 } ||
            settings.TeacherPhoto is not { Lossless: false, Quality: > 0 and < 100, MaxSide: > 0 and <= 768 })
            throw new InvalidOperationException("Invalid image processing limits.");

        string? root = builder.Configuration["FileStorage:RootPath"];
        if (string.IsNullOrWhiteSpace(root) && builder.Environment.IsDevelopment())
            root = Path.GetFullPath("../../.local/storage", builder.Environment.ContentRootPath);
        if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root))
            throw new InvalidOperationException("Set FileStorage:RootPath to an absolute private directory.");
        root = Path.GetFullPath(root);
        var relative = Path.GetRelativePath(builder.Environment.ContentRootPath, root);
        if (!Path.IsPathRooted(relative) && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidOperationException("File storage must be outside the application directory.");

        builder.Services.AddSingleton(settings)
            .AddSingleton(new FileStorageOptions { RootPath = root })
            .AddSingleton<LocalFileStorage>()
            .AddSingleton<IFileStorage>(services => services.GetRequiredService<LocalFileStorage>())
            .AddSingleton<UploadSpool>()
            .AddScoped<LibraryUpload>()
            .AddScoped<ImageService>();
        builder.Services.AddRateLimiter(options => options.AddConcurrencyLimiter(ImageUploadRequest.Policy, limit =>
        {
            limit.PermitLimit = settings.MaxConcurrentUploads;
            limit.QueueLimit = 0;
        }));
    }
}
