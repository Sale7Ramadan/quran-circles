using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Library;
using QuranCircles.BS.Features.Library.Models;

namespace QuranCircles.Api.Features.Library;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ApiController, AllowAnonymous, Route("api/v1/library")]
public sealed class PublicLibraryController(LibraryService library) : ControllerBase
{
    [HttpGet("categories/{id:guid}/image")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "image/webp")]
    public async Task<IActionResult> CategoryImage(Guid id, CancellationToken ct) =>
        Media(await library.PublicImageAsync(id, false, ct));

    [HttpGet("contents/{id:guid}/cover")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "image/webp")]
    public async Task<IActionResult> Cover(Guid id, CancellationToken ct) =>
        Media(await library.PublicImageAsync(id, true, ct));

    [HttpGet("attachments/{id:guid}/file")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "image/webp", "audio/mpeg")]
    [ProducesResponseType<Stream>(StatusCodes.Status206PartialContent, "audio/mpeg")]
    [ProducesResponseType(StatusCodes.Status416RangeNotSatisfiable)]
    public async Task<IActionResult> FileById(Guid id, CancellationToken ct) =>
        Media(await library.PublicFileAsync(id, ct));

    private FileStreamResult Media(MediaFile file) =>
        File(file.Stream, file.ContentType, enableRangeProcessing: file.ContentType == "audio/mpeg");

    [HttpGet("categories")]
    public Task<PublicCategory[]> Categories(CancellationToken ct) => library.GetPublicCategoriesAsync(ct);

    [HttpGet("categories/{id:guid}/contents")]
    public Task<LibraryPage<PublicContent>> CategoryContents(Guid id, CancellationToken ct,
        string? search = null, int page = 1, int pageSize = 30) =>
        library.GetPublicContentsAsync(id, search, page, pageSize, ct);

    [HttpGet("contents")]
    public Task<LibraryPage<PublicContent>> Contents(CancellationToken ct, Guid? categoryId = null,
        string? search = null, int page = 1, int pageSize = 30) =>
        library.GetPublicContentsAsync(categoryId, search, page, pageSize, ct);

    [HttpGet("contents/{id:guid}")]
    public Task<PublicContent> GetContent(Guid id, CancellationToken ct) =>
        library.GetPublicContentAsync(id, ct);

    [HttpGet("contents/{id:guid}/sections")]
    public Task<PublicSection[]> Sections(Guid id, CancellationToken ct) =>
        library.GetPublicSectionsAsync(id, ct);

    [HttpGet("sections/{id:guid}")]
    public Task<PublicSection> GetSection(Guid id, CancellationToken ct) =>
        library.GetPublicSectionAsync(id, ct);
}
