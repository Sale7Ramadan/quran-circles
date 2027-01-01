using System.Net;
using QuranCircles.Api.Features.Library.Requests;
using QuranCircles.BS.Features.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuranCircles.BS.Features.Library;
using QuranCircles.BS.Features.Library.Models;

namespace QuranCircles.Api.Features.Library;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ApiController, Authorize(Roles = Roles.SuperAdmin), Route("api/v1/admin/library")]
public sealed partial class AdminLibraryController(LibraryService library) : ControllerBase
{
    private IPAddress? Ip => HttpContext.Connection.RemoteIpAddress;

    [HttpGet("categories")]
    public Task<CategoryDetails[]> Categories(CancellationToken ct) => library.GetAdminCategoriesAsync(ct);

    [HttpGet("contents")]
    public Task<LibraryPage<ContentDetails>> Contents(CancellationToken ct, Guid? categoryId = null,
        string? search = null, bool? isPublished = null, int page = 1, int pageSize = 30) =>
        library.GetAdminContentsAsync(categoryId, search, page, pageSize, isPublished, ct);

    [HttpGet("contents/{id:guid}")]
    public Task<ContentDetails> GetContent(Guid id, CancellationToken ct) =>
        library.GetAdminContentAsync(id, ct);

    [HttpPost("contents/{id:guid}/publish")]
    public Task<ContentDetails> Publish(Guid id, LibraryVersionRequest request, CancellationToken ct) =>
        library.SetPublicationAsync(id, request.Version, true, Ip, ct);

    [HttpPost("contents/{id:guid}/unpublish")]
    public Task<ContentDetails> Unpublish(Guid id, LibraryVersionRequest request, CancellationToken ct) =>
        library.SetPublicationAsync(id, request.Version, false, Ip, ct);

    [HttpGet("contents/{id:guid}/sections")]
    public Task<SectionDetails[]> Sections(Guid id, CancellationToken ct) =>
        library.GetAdminSectionsAsync(id, ct);

    [HttpPut("contents/{id:guid}/sections/order")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reorder(Guid id, ReorderSectionsRequest request, CancellationToken ct)
    {
        await library.ReorderSectionsAsync(id, request.ContentVersion, request.SectionIds, Ip, ct);
        return NoContent();
    }

    [HttpPost("categories")]
    [ProducesResponseType<CategoryDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CategoryDetails>> CreateCategory(CreateCategoryRequest request, CancellationToken ct)
    {
        var created = await library.CreateCategoryAsync(request.Name, request.Description,
            request.DisplayOrder, Ip, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPatch("categories/{id:guid}")]
    public Task<CategoryDetails> PatchCategory(Guid id, PatchCategoryRequest request, CancellationToken ct) =>
        library.PatchCategoryAsync(id, request.Version, request.Changes, Ip, ct);

    [HttpDelete("categories/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteCategory(Guid id, [FromBody] LibraryVersionRequest request, CancellationToken ct)
    {
        await library.DeleteCategoryAsync(id, request.Version, Ip, ct);
        return NoContent();
    }

    [HttpPost("contents")]
    [ProducesResponseType<ContentDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ContentDetails>> CreateContent(CreateContentRequest request, CancellationToken ct)
    {
        var created = await library.CreateContentAsync(request.CategoryId, request.Title, request.Description,
            request.DisplayOrder, Ip, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPatch("contents/{id:guid}")]
    public Task<ContentDetails> PatchContent(Guid id, PatchContentRequest request, CancellationToken ct) =>
        library.PatchContentAsync(id, request.Version, request.Changes, Ip, ct);

    [HttpDelete("contents/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteContent(Guid id, [FromBody] LibraryVersionRequest request, CancellationToken ct)
    {
        await library.DeleteContentAsync(id, request.Version, Ip, ct);
        return NoContent();
    }

    [HttpPost("contents/{id:guid}/sections")]
    [ProducesResponseType<SectionDetails>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SectionDetails>> CreateSection(Guid id, CreateSectionRequest request, CancellationToken ct)
    {
        var created = await library.CreateSectionAsync(id, request.ContentVersion, request.Title, request.Body,
            request.DisplayOrder, Ip, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPatch("sections/{id:guid}")]
    public Task<SectionDetails> PatchSection(Guid id, PatchSectionRequest request, CancellationToken ct) =>
        library.PatchSectionAsync(id, request.Version, request.Changes, Ip, ct);

    [HttpDelete("sections/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteSection(Guid id, [FromBody] LibraryVersionRequest request, CancellationToken ct)
    {
        await library.DeleteSectionAsync(id, request.Version, Ip, ct);
        return NoContent();
    }
}
