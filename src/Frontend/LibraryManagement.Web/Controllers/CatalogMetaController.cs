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
            var authorsTask = _apiClient.GetPagedAsync<AuthorDto>("authors?page=1&pageSize=100");
            var categoriesTask = _apiClient.GetPagedAsync<CategoryDto>("categories?page=1&pageSize=100");
            var publishersTask = _apiClient.GetPagedAsync<PublisherDto>("publishers?page=1&pageSize=100");
            await Task.WhenAll(authorsTask, categoriesTask, publishersTask);

            vm.Authors = authorsTask.Result.Items;
            vm.Categories = categoriesTask.Result.Items;
            vm.Publishers = publishersTask.Result.Items;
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

        var trimmed = name.Trim();
        object payload = type == "Author"
            ? new { fullName = trimmed }
            : new { name = trimmed };

        try
        {
            await _apiClient.PostAsync<object, object>(endpoint, payload);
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
    public async Task<IActionResult> DeleteItem(string type, long id)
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
