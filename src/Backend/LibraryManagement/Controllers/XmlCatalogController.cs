using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using LibraryManagement.Models;
using LibraryManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Controllers;

[ApiController]
[Route("api/xml/catalog")]
public class XmlCatalogController : ControllerBase
{
    private readonly IXmlCatalogService _xmlCatalogService;

    public XmlCatalogController(IXmlCatalogService xmlCatalogService)
    {
        _xmlCatalogService = xmlCatalogService;
    }

    [HttpPost("import")]
    [Authorize(Roles = $"{nameof(RoleName.ADMINISTRATOR)},{nameof(RoleName.LIBRARIAN)}")]
    [Consumes("multipart/form-data", "application/xml", "text/xml")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 11 * 1024 * 1024)]
    [ProducesResponseType(typeof(XmlCatalogImportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(XmlValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Import(IFormFile? file, CancellationToken ct)
    {
        var actorUserId = User.GetUserId();

        try
        {
            if (Request.HasFormContentType)
            {
                var upload = file ?? Request.Form.Files.GetFile("file");
                if (upload is null || upload.Length == 0)
                {
                    throw ApiException.BadRequest("XML_FILE_REQUIRED", "An XML file in form field 'file' is required.");
                }

                await using var stream = upload.OpenReadStream();
                var result = await _xmlCatalogService.ImportCatalogAsync(stream, actorUserId, ct);
                return Ok(result);
            }

            if (!IsXmlContentType(Request.ContentType))
            {
                throw ApiException.BadRequest(
                    "INVALID_CONTENT_TYPE",
                    "Expected multipart/form-data with field 'file' or an application/xml request body.");
            }

            var rawResult = await _xmlCatalogService.ImportCatalogAsync(Request.Body, actorUserId, ct);
            return Ok(rawResult);
        }
        catch (CatalogXmlValidationException ex)
        {
            var errorResponse = new XmlValidationErrorResponse
            {
                Timestamp = DateTime.UtcNow,
                Status = StatusCodes.Status400BadRequest,
                Title = "XML Validation Failed",
                Code = "XML_VALIDATION_FAILED",
                Detail = ex.Message,
                Path = HttpContext.Request.Path.Value ?? string.Empty,
                Errors = ex.Errors
            };

            return BadRequest(errorResponse);
        }
    }

    [HttpGet("export")]
    [Authorize(Roles = $"{nameof(RoleName.ADMINISTRATOR)},{nameof(RoleName.LIBRARIAN)},{nameof(RoleName.LIBRARY_MANAGER)}")]
    [Produces("application/xml")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> Export(CancellationToken ct)
    {
        var bytes = await _xmlCatalogService.ExportCatalogAsync(ct);
        return File(bytes, "application/xml; charset=utf-8", "library-catalog.xml");
    }

    private static bool IsXmlContentType(string? contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType))
        {
            return false;
        }

        var mediaType = contentType.Split(';', 2)[0].Trim();
        return string.Equals(mediaType, "application/xml", StringComparison.OrdinalIgnoreCase)
            || string.Equals(mediaType, "text/xml", StringComparison.OrdinalIgnoreCase);
    }
}
