using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;
using QuranCircles.Api.Features.Files;
using QuranCircles.Api.Features.Library.Requests;
using QuranCircles.BS.Features.Files;
using QuranCircles.BS.Features.Library.Models;

namespace QuranCircles.Api.Features.Library;

public sealed partial class AdminLibraryController
{
    [HttpGet("categories/{id:guid}/image")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "image/webp")]
    public async Task<IActionResult> CategoryImage(Guid id, CancellationToken ct) =>
        Media(await library.AdminImageAsync(id, false, ct));

    [HttpPut("categories/{id:guid}/image")]
    [EnableRateLimiting(ImageUploadRequest.Policy), RequestSizeLimit(ImageUploadRequest.RequestLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetCategoryImage(Guid id, [FromHeader(Name = "X-Record-Version")] uint version,
        [FromForm] ImageUploadRequest request, CancellationToken ct)
    {
        await request.ReadAsync(Request.Form, async file =>
        {
            await library.ChangeImageAsync(id, false, version, file, Ip, ct);
            return true;
        });
        return NoContent();
    }

    [HttpDelete("categories/{id:guid}/image")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveCategoryImage(Guid id, [FromHeader(Name = "X-Record-Version")] uint version,
        CancellationToken ct)
    {
        await library.ChangeImageAsync(id, false, version, null, Ip, ct);
        return NoContent();
    }

    [HttpGet("contents/{id:guid}/cover")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "image/webp")]
    public async Task<IActionResult> Cover(Guid id, CancellationToken ct) =>
        Media(await library.AdminImageAsync(id, true, ct));

    [HttpPut("contents/{id:guid}/cover")]
    [EnableRateLimiting(ImageUploadRequest.Policy), RequestSizeLimit(ImageUploadRequest.RequestLimit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetCover(Guid id, [FromHeader(Name = "X-Record-Version")] uint version,
        [FromForm] ImageUploadRequest request, CancellationToken ct)
    {
        await request.ReadAsync(Request.Form, async file =>
        {
            await library.ChangeImageAsync(id, true, version, file, Ip, ct);
            return true;
        });
        return NoContent();
    }

    [HttpDelete("contents/{id:guid}/cover")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveCover(Guid id, [FromHeader(Name = "X-Record-Version")] uint version,
        CancellationToken ct)
    {
        await library.ChangeImageAsync(id, true, version, null, Ip, ct);
        return NoContent();
    }

    [HttpGet("attachments/{id:guid}/file")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "image/webp", "audio/mpeg")]
    [ProducesResponseType<Stream>(StatusCodes.Status206PartialContent, "audio/mpeg")]
    [ProducesResponseType(StatusCodes.Status416RangeNotSatisfiable)]
    public async Task<IActionResult> FileById(Guid id, CancellationToken ct) =>
        Media(await library.AdminFileAsync(id, ct));

    private FileStreamResult Media(MediaFile file) =>
        File(file.Stream, file.ContentType, enableRangeProcessing: file.ContentType == "audio/mpeg");

    [HttpPost("sections/{id:guid}/attachments")]
    [StreamUpload, Consumes("multipart/form-data"), EnableRateLimiting(ImageUploadRequest.Policy)]
    [RequestSizeLimit(31 * 1024 * 1024)]
    [ProducesResponseType<UploadResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<UploadResult>(StatusCodes.Status201Created)]
    public async Task<ActionResult<UploadResult>> Upload(Guid id, [FromHeader(Name = "X-Upload-Id")] Guid uploadId,
        [FromHeader(Name = "X-Record-Version")] uint version, [FromServices] LibraryUpload upload, CancellationToken ct)
    {
        await library.EnsureUploadAllowedAsync(id, uploadId, ct);
        if (version == 0 || !MediaTypeHeaderValue.TryParse(Request.ContentType, out var mime))
            return BadRequest();
        var boundary = HeaderUtilities.RemoveQuotes(mime.Boundary).Value;
        if (string.IsNullOrWhiteSpace(boundary) || boundary.Length > 128) return BadRequest();

        var reader = new MultipartReader(boundary, Request.Body);
        try
        {
            var part = await reader.ReadNextSectionAsync(ct);
            if (part == null || !ContentDispositionHeaderValue.TryParse(part.ContentDisposition, out var disposition)
                || !disposition.IsFileDisposition() || HeaderUtilities.RemoveQuotes(disposition.Name).Value != "file")
                return BadRequest();
            var name = HeaderUtilities.RemoveQuotes(disposition.FileNameStar.HasValue
                ? disposition.FileNameStar : disposition.FileName).Value;
            if (string.IsNullOrWhiteSpace(name)) return BadRequest();
            bool audio = Path.GetExtension(name).Equals(".mp3", StringComparison.OrdinalIgnoreCase);
            if (!audio && Request.ContentLength > ImageUploadRequest.RequestLimit)
                throw new ImageException(ImageError.TooLarge);
            await using var staged = await upload.StageAsync(part.Body, audio, ct);
            if (await reader.ReadNextSectionAsync(ct) != null) return BadRequest();
            var result = await library.UploadAsync(id, uploadId, version,
                new UploadedFile(name, part.ContentType ?? "", staged.Length, staged), Ip, ct);
            return StatusCode(result.Created ? 201 : 200, result);
        }
        catch (InvalidDataException) { return BadRequest(); }
    }

    [HttpDelete("attachments/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveAttachment(Guid id, [FromBody] LibraryVersionRequest request, CancellationToken ct)
    {
        await library.DeleteAttachmentAsync(id, request.Version, Ip, ct);
        return NoContent();
    }

    [HttpPut("sections/{id:guid}/attachments/order")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> OrderAttachments(Guid id, ReorderAttachmentsRequest request, CancellationToken ct)
    {
        await library.ReorderAttachmentsAsync(id, request.SectionVersion, request.AttachmentIds, Ip, ct);
        return NoContent();
    }
}
