using LibraryManagement.Web.Filters;
using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Web.Controllers;

[RequireRole]
public class LoansController : Controller
{
    private readonly IApiClient _apiClient;

    public LoansController(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? status,
        DateOnly? fromDate,
        DateOnly? toDate,
        int page = 1,
        int pageSize = 15)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var vm = new LoanListViewModel
        {
            StatusFilter = status,
            FromDate = fromDate,
            ToDate = toDate,
            Page = page,
            PageSize = pageSize
        };

        var parts = new List<string>
        {
            $"page={page}",
            $"pageSize={pageSize}"
        };
        if (!string.IsNullOrWhiteSpace(status))
        {
            parts.Add($"status={Uri.EscapeDataString(status.Trim())}");
        }
        if (fromDate.HasValue)
        {
            parts.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
        }
        if (toDate.HasValue)
        {
            parts.Add($"toDate={toDate.Value:yyyy-MM-dd}");
        }

        try
        {
            vm.Result = await _apiClient.GetPagedAsync<LoanDto>($"loans?{string.Join('&', parts)}");
            vm.Loans = vm.Result.Items;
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
            var loan = await _apiClient.GetAsync<LoanDetailDto>($"loans/{id}");
            if (loan is null)
            {
                return NotFound();
            }

            if (loan.StatusHistory.Count == 0)
            {
                try
                {
                    loan.StatusHistory = await _apiClient.GetAsync<List<LoanStatusHistoryDto>>($"loans/{id}/history") ?? new();
                }
                catch (ApiException)
                {
                    // Keep empty if history endpoint is unavailable.
                }
            }

            return View(loan);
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
    public async Task<IActionResult> Create(long readerId, string? copyCode, long? copyId, string? note)
    {
        var trimmedCode = copyCode?.Trim();
        if (!copyId.HasValue && long.TryParse(trimmedCode, out var parsedId) && parsedId > 0)
        {
            copyId = parsedId;
            trimmedCode = null;
        }

        if (readerId <= 0 || (string.IsNullOrWhiteSpace(trimmedCode) && (!copyId.HasValue || copyId.Value <= 0)))
        {
            TempData["ErrorMessage"] = "Valid Reader ID and Copy Code (or Copy ID) are required.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var created = await _apiClient.PostAsync<object, LoanDto>("loans", new
            {
                readerId,
                copyCode = string.IsNullOrWhiteSpace(trimmedCode) ? null : trimmedCode.ToUpperInvariant(),
                copyId,
                note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
            });
            TempData["SuccessMessage"] = "Loan created successfully.";
            return created is { Id: > 0 }
                ? RedirectToAction(nameof(Details), new { id = created.Id })
                : RedirectToAction(nameof(Index));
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
    public async Task<IActionResult> Return(long id, string conditionOnReturn = "GOOD", string? conditionNote = null)
    {
        var condition = conditionOnReturn.Trim().ToUpperInvariant();
        if (condition is not ("GOOD" or "DAMAGED" or "LOST"))
        {
            condition = "GOOD";
        }

        try
        {
            var result = await _apiClient.PostAsync<object, ReturnLoanResponseDto>(
                $"loans/{id}/return",
                new
                {
                    conditionOnReturn = condition,
                    conditionNote = string.IsNullOrWhiteSpace(conditionNote) ? condition : conditionNote.Trim(),
                    notes = string.IsNullOrWhiteSpace(conditionNote) ? null : conditionNote.Trim()
                });

            var penaltyInfo = result is { PenaltyAmount: > 0 }
                ? $" Penalty created: {result.PenaltyAmount:N0}."
                : string.Empty;
            TempData["SuccessMessage"] = $"Book returned ({condition}).{penaltyInfo}";
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole("Administrator", "Librarian", "Reader")]
    public async Task<IActionResult> Renew(long id)
    {
        try
        {
            await _apiClient.PostAsync<object, object>($"loans/{id}/renew", new { });
            TempData["SuccessMessage"] = "Loan renewed successfully.";
        }
        catch (ApiException ex)
        {
            TempData["ErrorMessage"] = ex.Error.DisplayMessage;
        }
        catch (HttpRequestException)
        {
            TempData["ErrorMessage"] = "Unable to reach the Backend API server. Please try again later.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}

public class LoanListViewModel
{
    public PagedResult<LoanDto> Result { get; set; } = new();
    public List<LoanDto> Loans { get; set; } = new();
    public string? StatusFilter { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 15;
    public string? ErrorMessage { get; set; }
}
