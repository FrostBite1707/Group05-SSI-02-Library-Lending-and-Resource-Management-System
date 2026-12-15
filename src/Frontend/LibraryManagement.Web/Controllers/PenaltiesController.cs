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
    public async Task<IActionResult> Index(string? status, int page = 1, int pageSize = 15)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var vm = new PenaltyListViewModel
        {
            StatusFilter = status,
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

        try
        {
            vm.Result = await _apiClient.GetPagedAsync<PenaltyDto>($"penalties?{string.Join('&', parts)}");
            vm.Penalties = vm.Result.Items;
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
    public async Task<IActionResult> Pay(long id, decimal paidAmount, string method = "CASH")
    {
        if (paidAmount <= 0)
        {
            TempData["ErrorMessage"] = "Paid amount must be greater than zero.";
            return RedirectToAction(nameof(Index));
        }

        var paymentMethod = method.Trim().ToUpperInvariant();
        if (paymentMethod is not ("CASH" or "CARD" or "TRANSFER" or "ONLINE"))
        {
            paymentMethod = "CASH";
        }

        try
        {
            await _apiClient.PostAsync<object, object>($"penalties/{id}/pay", new
            {
                amount = paidAmount,
                paidAmount,
                paymentMethod,
                method = paymentMethod
            });
            TempData["SuccessMessage"] = $"Penalty #{id} payment recorded successfully.";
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
    public async Task<IActionResult> Waive(long id, string reason)
    {
        var trimmed = reason?.Trim() ?? string.Empty;
        if (trimmed.Length < 1 || trimmed.Length > 255)
        {
            TempData["ErrorMessage"] = "Waive reason must be between 1 and 255 characters.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await _apiClient.PostAsync<object, object>($"penalties/{id}/waive", new
            {
                reason = trimmed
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
    public PagedResult<PenaltyDto> Result { get; set; } = new();
    public List<PenaltyDto> Penalties { get; set; } = new();
    public string? StatusFilter { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 15;
    public string? ErrorMessage { get; set; }
}
