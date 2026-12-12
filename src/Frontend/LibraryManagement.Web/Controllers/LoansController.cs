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
    public async Task<IActionResult> Index(string? status)
    {
        var vm = new LoanListViewModel { StatusFilter = status };
        var path = string.IsNullOrWhiteSpace(status)
            ? "loans"
            : $"loans?status={Uri.EscapeDataString(status)}";

        try
        {
            vm.Loans = await _apiClient.GetAsync<List<LoanDto>>(path) ?? new();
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
            var loan = await _apiClient.GetAsync<LoanDetailDto>($"loans/{id}");
            if (loan is null)
            {
                return NotFound();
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
    public async Task<IActionResult> Create(int readerId, int copyId, string? note)
    {
        if (readerId <= 0 || copyId <= 0)
        {
            TempData["ErrorMessage"] = "Valid Reader ID and Copy ID are required.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var created = await _apiClient.PostAsync<object, LoanDto>("loans", new
            {
                readerId,
                copyId,
                note = note?.Trim()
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
    public async Task<IActionResult> Return(int id, string? conditionNote)
    {
        try
        {
            var result = await _apiClient.PostAsync<object, ReturnLoanResponseDto>(
                $"loans/{id}/return",
                new { conditionNote = string.IsNullOrWhiteSpace(conditionNote) ? "Good" : conditionNote.Trim() });

            var penaltyInfo = result is { PenaltyAmount: > 0 }
                ? $" Penalty created: {result.PenaltyAmount:N0}."
                : string.Empty;
            TempData["SuccessMessage"] = $"Book returned.{penaltyInfo}";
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
    public async Task<IActionResult> Renew(int id)
    {
        try
        {
            await _apiClient.PostAsync<object, LoanDto>($"loans/{id}/renew", new { });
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
    public List<LoanDto> Loans { get; set; } = new();
    public string? StatusFilter { get; set; }
    public string? ErrorMessage { get; set; }
}
