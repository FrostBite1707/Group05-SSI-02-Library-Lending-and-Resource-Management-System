using LibraryManagement.Web.Filters;
using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Web.Controllers;

[RequireRole("Administrator", "Librarian", "LibraryManager")]
public class XmlCatalogController : Controller
{
    private const long MaxXmlFileBytes = 10 * 1024 * 1024;
    private readonly IApiClient _apiClient;

    public XmlCatalogController(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View(new XmlCatalogIndexViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> Import(IFormFile? file, CancellationToken cancellationToken)
    {
        var vm = new XmlCatalogIndexViewModel();

        if (file is null || file.Length == 0)
        {
            vm.ErrorMessage = "Please select a non-empty .xml file to import.";
            return View(nameof(Index), vm);
        }

        if (!string.Equals(Path.GetExtension(file.FileName), ".xml", StringComparison.OrdinalIgnoreCase))
        {
            vm.ErrorMessage = "Only .xml files are allowed for catalog import.";
            return View(nameof(Index), vm);
        }

        if (file.Length > MaxXmlFileBytes)
        {
            vm.ErrorMessage = "XML file size must not exceed 10 MB.";
            return View(nameof(Index), vm);
        }

        try
        {
            vm.ImportResult = await _apiClient.PostMultipartAsync<XmlCatalogImportResponseDto>(
                "xml/catalog/import",
                file,
                "file",
                cancellationToken);
        }
        catch (ApiException ex)
        {
            if (ex.StatusCode == StatusCodes.Status400BadRequest)
            {
                vm.ErrorMessage = ex.Error.DisplayMessage;
                vm.ValidationErrors = ex.Error.AllErrors
                    .Where(e => !string.IsNullOrWhiteSpace(e.Message) || e.Line.HasValue || e.Column.HasValue)
                    .ToList();
            }
            else if (ex.StatusCode == StatusCodes.Status409Conflict)
            {
                vm.IsConflictError = true;
                vm.ErrorMessage = $"Business conflict (transaction rolled back, no data changed): {ex.Error.DisplayMessage}";
            }
            else
            {
                vm.ErrorMessage = ex.Error.DisplayMessage;
            }
        }
        catch (HttpRequestException)
        {
            vm.ErrorMessage = "Unable to reach the Backend API server. Please try again later.";
        }

        return View(nameof(Index), vm);
    }

    [HttpGet]
    public async Task<IActionResult> Export(CancellationToken cancellationToken)
    {
        try
        {
            var (bytes, _, _) = await _apiClient.GetBytesAsync("xml/catalog/export", cancellationToken);
            return File(bytes, "application/xml; charset=utf-8", "library-catalog-export.xml");
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
            return RedirectToAction(nameof(Index));
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
            return RedirectToAction(nameof(Index));
        }
    }
}
