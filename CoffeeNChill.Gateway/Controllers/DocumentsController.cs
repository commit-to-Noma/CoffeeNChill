using CoffeeNChill.Gateway.Clients;
using CoffeeNChill.Gateway.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeNChill.Gateway.Controllers;

/// <summary>Staff documents (stored in Azure Blob Storage, served by the Functions app). Staff or Admin only.</summary>
[Route("api/documents")]
[Tags("Documents")]
[Authorize(Roles = "Admin,Staff")]
public class DocumentsController : ApiControllerBase
{
    private const long MaxUploadBytes = 25 * 1024 * 1024;

    private readonly IFunctionsApiClient _functions;

    public DocumentsController(IFunctionsApiClient functions)
    {
        _functions = functions;
    }

    /// <summary>List all staff documents.</summary>
    /// <response code="200">Metadata for every stored document.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<StaffDocumentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<StaffDocumentDto>>> List(CancellationToken ct)
    {
        return Ok(await _functions.ListDocumentsAsync(ct));
    }

    /// <summary>Upload a staff document.</summary>
    /// <remarks>Send as multipart/form-data with a "file" part and a "directoryName" field. Max 25 MB.</remarks>
    /// <param name="form">The file and the folder to file it under.</param>
    /// <response code="201">Uploaded. The Location header points at the download endpoint.</response>
    /// <response code="400">No file, missing directoryName, or file too large.</response>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxUploadBytes)]
    [ProducesResponseType(typeof(StaffDocumentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StaffDocumentDto>> Upload([FromForm] UploadDocumentForm form, CancellationToken ct)
    {
        if (form.File.Length == 0)
        {
            ModelState.AddModelError(nameof(form.File), "The uploaded file is empty.");
            return ValidationProblem(ModelState);
        }

        var document = await _functions.UploadDocumentAsync(form.File, form.DirectoryName.Trim(), ct);
        return CreatedAtAction(nameof(Download), new { fileName = document.FileName }, document);
    }

    /// <summary>Download a staff document.</summary>
    /// <param name="fileName">Exact file name, e.g. handbook.pdf.</param>
    /// <response code="200">The file contents.</response>
    /// <response code="404">No document with that name.</response>
    [HttpGet("{fileName}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Download(string fileName, CancellationToken ct)
    {
        var response = await _functions.DownloadDocumentAsync(fileName, ct);
        if (response is null)
            return NotFoundProblem($"Document '{fileName}' was not found.");

        // Dispose the downstream response only once we have finished streaming it to the client.
        HttpContext.Response.RegisterForDispose(response);

        var stream = await response.Content.ReadAsStreamAsync(ct);
        var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";
        return File(stream, contentType, fileName);
    }

    /// <summary>Delete a staff document.</summary>
    /// <param name="fileName">Exact file name.</param>
    /// <response code="204">Deleted.</response>
    /// <response code="404">No document with that name.</response>
    [HttpDelete("{fileName}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string fileName, CancellationToken ct)
    {
        var deleted = await _functions.DeleteDocumentAsync(fileName, ct);
        return deleted ? NoContent() : NotFoundProblem($"Document '{fileName}' was not found.");
    }
}
