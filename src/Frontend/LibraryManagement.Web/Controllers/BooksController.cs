using LibraryManagement.Web.Filters;
using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Web.Controllers;

[RequireRole]
public class BooksController : Controller
{
    private readonly IApiClient _apiClient;

    public BooksController(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? q,
        int? categoryId,
        int? publisherId,
        bool availableOnly = false,
        string sortBy = "title",
        string sortDir = "asc",
        int page = 1,
        int pageSize = 10)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var vm = new BookListViewModel
        {
            Query = q,
            CategoryId = categoryId,
            PublisherId = publisherId,
            AvailableOnly = availableOnly,
            SortBy = sortBy,
            SortDir = sortDir,
            Page = page,
            PageSize = pageSize
        };

        var queryParts = new List<string>
        {
            $"page={page}",
            $"pageSize={pageSize}",
            $"sortBy={Uri.EscapeDataString(sortBy)}",
            $"sortDir={Uri.EscapeDataString(sortDir)}"
        };

        if (!string.IsNullOrWhiteSpace(q))
        {
            queryParts.Add($"q={Uri.EscapeDataString(q.Trim())}");
        }

        if (categoryId.HasValue)
        {
            queryParts.Add($"categoryId={categoryId.Value}");
        }

        if (publisherId.HasValue)
        {
            queryParts.Add($"publisherId={publisherId.Value}");
        }

        if (availableOnly)
        {
            queryParts.Add("availableOnly=true");
        }

        try
        {
            vm.Categories = await _apiClient.GetAsync<List<CategoryDto>>("categories") ?? new();
            vm.Publishers = await _apiClient.GetAsync<List<PublisherDto>>("publishers") ?? new();
            vm.Result = await _apiClient.GetAsync<PagedResult<BookSummaryDto>>($"books?{string.Join('&', queryParts)}")
                ?? new PagedResult<BookSummaryDto>();
        }
        catch (ApiException ex)
        {
            vm.ErrorMessage = ex.Error.DisplayMessage;
        }
        catch (HttpRequestException)
        {
            vm.ErrorMessage = "Unable to reach the Backend API server. Please try again later.";
        }

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var book = await _apiClient.GetAsync<BookDetailDto>($"books/{id}");
            if (book is null)
            {
                return NotFound();
            }

            // Ensure copies are loaded even if the detail endpoint omits them.
            if (book.Copies.Count == 0)
            {
                book.Copies = await _apiClient.GetAsync<List<CopyDto>>($"books/{id}/copies") ?? new();
            }

            return View(book);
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

    [HttpGet]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> Create()
    {
        var vm = await BuildFormViewModelAsync(new BookUpsertModel());
        return View("CreateEdit", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> Create(BookUpsertModel form)
    {
        if (!ModelState.IsValid)
        {
            return View("CreateEdit", await BuildFormViewModelAsync(form));
        }

        try
        {
            var created = await _apiClient.PostAsync<object, BookDetailDto>("books", new
            {
                isbn = form.Isbn.Trim(),
                title = form.Title.Trim(),
                publicationYear = form.PublicationYear,
                categoryId = form.CategoryId,
                publisherId = form.PublisherId,
                authorIds = form.AuthorIds.Distinct().ToList()
            });

            TempData["SuccessMessage"] = "Book created successfully.";
            return created is { Id: > 0 }
                ? RedirectToAction(nameof(Details), new { id = created.Id })
                : RedirectToAction(nameof(Index));
        }
        catch (ApiException ex)
        {
            AddApiErrors(ex);
            return View("CreateEdit", await BuildFormViewModelAsync(form));
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "Unable to reach the Backend API server. Please try again later.");
            return View("CreateEdit", await BuildFormViewModelAsync(form));
        }
    }

    [HttpGet]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> Edit(int id)
    {
        try
        {
            var book = await _apiClient.GetAsync<BookDetailDto>($"books/{id}");
            if (book is null)
            {
                return NotFound();
            }

            var form = new BookUpsertModel
            {
                Id = book.Id,
                Isbn = book.Isbn,
                Title = book.Title,
                PublicationYear = book.PublicationYear,
                CategoryId = book.CategoryId,
                PublisherId = book.PublisherId,
                AuthorIds = book.AuthorDetails.Select(a => a.Id).ToList()
            };

            return View("CreateEdit", await BuildFormViewModelAsync(form));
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> Edit(int id, BookUpsertModel form)
    {
        form.Id = id;
        if (!ModelState.IsValid)
        {
            return View("CreateEdit", await BuildFormViewModelAsync(form));
        }

        try
        {
            await _apiClient.PutAsync<object, BookDetailDto>($"books/{id}", new
            {
                isbn = form.Isbn.Trim(),
                title = form.Title.Trim(),
                publicationYear = form.PublicationYear,
                categoryId = form.CategoryId,
                publisherId = form.PublisherId,
                authorIds = form.AuthorIds.Distinct().ToList()
            });

            TempData["SuccessMessage"] = "Book updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ApiException ex)
        {
            AddApiErrors(ex);
            return View("CreateEdit", await BuildFormViewModelAsync(form));
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "Unable to reach the Backend API server. Please try again later.");
            return View("CreateEdit", await BuildFormViewModelAsync(form));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _apiClient.DeleteAsync($"books/{id}");
            TempData["SuccessMessage"] = "Book deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> AddCopy(int bookId, CreateCopyModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Copy code must be between 3 and 50 characters.";
            return RedirectToAction(nameof(Details), new { id = bookId });
        }

        try
        {
            await _apiClient.PostAsync<object, CopyDto>($"books/{bookId}/copies", new
            {
                copyCode = model.CopyCode.Trim(),
                status = model.Status
            });
            TempData["SuccessMessage"] = $"Copy '{model.CopyCode}' added.";
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
        }

        return RedirectToAction(nameof(Details), new { id = bookId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> UpdateCopyStatus(int bookId, int copyId, string status)
    {
        try
        {
            await _apiClient.PutAsync<object, CopyDto>($"copies/{copyId}/status", new { status });
            TempData["SuccessMessage"] = "Copy status updated.";
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
        }

        return RedirectToAction(nameof(Details), new { id = bookId });
    }

    private async Task<BookFormViewModel> BuildFormViewModelAsync(BookUpsertModel form)
    {
        var vm = new BookFormViewModel { Form = form };
        try
        {
            vm.Categories = await _apiClient.GetAsync<List<CategoryDto>>("categories") ?? new();
            vm.Publishers = await _apiClient.GetAsync<List<PublisherDto>>("publishers") ?? new();
            vm.Authors = await _apiClient.GetAsync<List<AuthorDto>>("authors") ?? new();
        }
        catch (ApiException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Error.DisplayMessage);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "Unable to load categories, publishers, or authors from API.");
        }

        return vm;
    }

    private void AddApiErrors(ApiException ex)
    {
        ModelState.AddModelError(string.Empty, ex.Error.DisplayMessage);
        foreach (var err in ex.Error.AllErrors)
        {
            if (!string.IsNullOrWhiteSpace(err.Message))
            {
                ModelState.AddModelError(err.Field ?? string.Empty, err.Message);
            }
        }
    }
}
