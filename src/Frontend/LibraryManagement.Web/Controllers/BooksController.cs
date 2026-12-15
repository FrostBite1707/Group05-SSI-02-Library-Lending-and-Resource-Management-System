using System.Text.RegularExpressions;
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
        long? categoryId,
        long? publisherId,
        bool availableOnly = false,
        string sortBy = "title",
        string sortDir = "asc",
        int page = 1,
        int pageSize = 10)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        sortBy = sortBy is "title" or "publicationYear" or "year" or "popularity" ? sortBy : "title";
        sortDir = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";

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
            var trimmedQ = q.Trim();
            var normalizedIsbnQuery = Regex.Replace(trimmedQ, @"[\s\-]", "");
            if (Regex.IsMatch(normalizedIsbnQuery, @"^97[89][0-9]{10}$"))
            {
                queryParts.Add($"isbn={Uri.EscapeDataString(normalizedIsbnQuery)}");
            }
            else
            {
                queryParts.Add($"q={Uri.EscapeDataString(trimmedQ)}");
            }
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
            var categoriesTask = _apiClient.GetPagedAsync<CategoryDto>("categories?page=1&pageSize=100");
            var publishersTask = _apiClient.GetPagedAsync<PublisherDto>("publishers?page=1&pageSize=100");
            var booksTask = _apiClient.GetPagedAsync<BookSummaryDto>($"books?{string.Join('&', queryParts)}");

            await Task.WhenAll(categoriesTask, publishersTask, booksTask);

            vm.Categories = categoriesTask.Result.Items;
            vm.Publishers = publishersTask.Result.Items;
            vm.Result = booksTask.Result;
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
    public async Task<IActionResult> Details(long id)
    {
        try
        {
            var book = await _apiClient.GetAsync<BookDetailDto>($"books/{id}");
            if (book is null)
            {
                return NotFound();
            }

            if (book.Copies.Count == 0)
            {
                book.Copies = (await _apiClient.GetPagedAsync<CopyDto>($"books/{id}/copies")).Items;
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

        var normalizedIsbn = Regex.Replace(form.Isbn.Trim(), @"[\s\-]", "");

        try
        {
            var created = await _apiClient.PostAsync<object, BookDetailDto>("books", new
            {
                isbn = normalizedIsbn,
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
    public async Task<IActionResult> Edit(long id)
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
                AuthorIds = book.Authors.Select(a => a.Id).ToList()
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
    public async Task<IActionResult> Edit(long id, BookUpsertModel form)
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
    public async Task<IActionResult> Delete(long id)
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
    public async Task<IActionResult> AddCopy(long bookId, CreateCopyModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Copy code must be 4-30 alphanumeric/hyphen characters.";
            return RedirectToAction(nameof(Details), new { id = bookId });
        }

        try
        {
            var status = model.Status.Trim().ToUpperInvariant();
            await _apiClient.PostAsync<object, CopyDto>($"books/{bookId}/copies", new
            {
                copyCode = model.CopyCode.Trim().ToUpperInvariant(),
                status,
                shelfLocation = string.IsNullOrWhiteSpace(model.ShelfLocation) ? null : model.ShelfLocation.Trim()
            });
            TempData["SuccessMessage"] = $"Copy '{model.CopyCode.Trim().ToUpperInvariant()}' added.";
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
    public async Task<IActionResult> UpdateCopyStatus(long bookId, long copyId, string status, string? reason)
    {
        var normalizedStatus = status.Trim().ToUpperInvariant();
        if (normalizedStatus is "DAMAGED" or "LOST" or "WITHDRAWN" && string.IsNullOrWhiteSpace(reason))
        {
            reason = $"Marked {normalizedStatus} via web UI";
        }

        try
        {
            await _apiClient.PatchAsync<object, CopyDto>($"copies/{copyId}/status", new
            {
                status = normalizedStatus,
                reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim()
            });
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
            var categoriesTask = _apiClient.GetPagedAsync<CategoryDto>("categories?page=1&pageSize=100");
            var publishersTask = _apiClient.GetPagedAsync<PublisherDto>("publishers?page=1&pageSize=100");
            var authorsTask = _apiClient.GetPagedAsync<AuthorDto>("authors?page=1&pageSize=100");
            await Task.WhenAll(categoriesTask, publishersTask, authorsTask);

            vm.Categories = categoriesTask.Result.Items;
            vm.Publishers = publishersTask.Result.Items;
            vm.Authors = authorsTask.Result.Items;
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
