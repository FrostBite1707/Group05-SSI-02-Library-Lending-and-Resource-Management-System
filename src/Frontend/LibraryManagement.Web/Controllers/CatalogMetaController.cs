using LibraryManagement.Web.Filters;
using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Web.Controllers;

[RequireRole("Administrator", "Librarian")]
public class CatalogMetaController : Controller
{
    private readonly IApiClient _apiClient;

    public CatalogMetaController(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var vm = new CatalogMetaViewModel();
        try
        {
            vm.Authors = await _apiClient.GetAsync<List<AuthorDto>>("authors") ?? new();
            vm.Categories = await _apiClient.GetAsync<List<CategoryDto>>("categories") ?? new();
            vm.Publishers = await _apiClient.GetAsync<List<PublisherDto>>("publishers") ?? new();
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
        }

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateItem(string type, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["ErrorMessage"] = "Name is required.";
            return RedirectToAction(nameof(Index));
        }

        var endpoint = ResolveEndpoint(type);
        if (endpoint is null)
        {
            return BadRequest();
        }

        try
        {
            await _apiClient.PostAsync<object, object>(endpoint, new { name = name.Trim() });
            TempData["SuccessMessage"] = $"{type} added successfully.";
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteItem(string type, int id)
    {
        var endpoint = ResolveEndpoint(type);
        if (endpoint is null)
        {
            return BadRequest();
        }

        try
        {
            await _apiClient.DeleteAsync($"{endpoint}/{id}");
            TempData["SuccessMessage"] = $"{type} deleted.";
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
        }

        return RedirectToAction(nameof(Index));
    }

    private static string? ResolveEndpoint(string type) => type switch
    {
        "Author" => "authors",
        "Category" => "categories",
        "Publisher" => "publishers",
        _ => null
    };
}

public class CatalogMetaViewModel
{
    public List<AuthorDto> Authors { get; set; } = new();
    public List<CategoryDto> Categories { get; set; } = new();
    public List<PublisherDto> Publishers { get; set; } = new();
}
