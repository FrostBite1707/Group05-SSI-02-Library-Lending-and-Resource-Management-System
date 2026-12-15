using LibraryManagement.Web.Filters;
using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Web.Controllers;

[RequireRole]
public class PenaltiesController : Controller
{
    private readonly IApiClient _apiClient;

    public PenaltiesController(IApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? status)
    {
        var vm = new PenaltyListViewModel { StatusFilter = status };
        var path = string.IsNullOrWhiteSpace(status)
            ? "penalties"
            : $"penalties?status={Uri.EscapeDataString(status)}";

        try
        {
            vm.Penalties = await _apiClient.GetAsync<List<PenaltyDto>>(path) ?? new();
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole("Administrator", "Librarian")]
    public async Task<IActionResult> Pay(int id, decimal paidAmount, string method = "Cash")
    {
        if (paidAmount <= 0)
        {
            TempData["ErrorMessage"] = "Paid amount must be greater than zero.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await _apiClient.PostAsync<object, object>($"penalties/{id}/pay", new
            {
                paidAmount,
                method
            });
            TempData["SuccessMessage"] = $"Penalty #{id} paid successfully.";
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
    [RequireRole("Administrator", "LibraryManager")]
    public async Task<IActionResult> Waive(int id, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["ErrorMessage"] = "A waive reason is required.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await _apiClient.PostAsync<object, object>($"penalties/{id}/waive", new
            {
                reason = reason.Trim()
            });
            TempData["SuccessMessage"] = $"Penalty #{id} waived.";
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
}

public class PenaltyListViewModel
{
    public List<PenaltyDto> Penalties { get; set; } = new();
    public string? StatusFilter { get; set; }
    public string? ErrorMessage { get; set; }
}
