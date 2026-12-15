using LibraryManagement.Web.Filters;
using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Web.Controllers;

[RequireRole("Administrator", "Librarian", "Reader")]
public class ReservationsController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly IAuthService _authService;

    public ReservationsController(IApiClient apiClient, IAuthService authService)
    {
        _apiClient = apiClient;
        _authService = authService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? status, int page = 1, int pageSize = 15)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var vm = new ReservationListViewModel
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
            vm.Result = await _apiClient.GetPagedAsync<ReservationDto>($"reservations?{string.Join('&', parts)}");
            vm.Reservations = vm.Result.Items;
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
    public async Task<IActionResult> Create(long? readerId, long bookId)
    {
        if (bookId <= 0)
        {
            TempData["ErrorMessage"] = "Valid Book ID is required.";
            return RedirectToAction(nameof(Index));
        }

        var currentUser = _authService.GetCurrentUser();
        long? effectiveReaderId = currentUser.Role == "Reader"
            ? currentUser.ReaderId
            : readerId;

        if (!effectiveReaderId.HasValue || effectiveReaderId.Value <= 0)
        {
            TempData["ErrorMessage"] = "Valid Reader ID is required.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await _apiClient.PostAsync<object, ReservationDto>("reservations", new
            {
                readerId = effectiveReaderId.Value,
                bookId
            });
            TempData["SuccessMessage"] = "Reservation created successfully.";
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
    public async Task<IActionResult> Cancel(long id)
    {
        try
        {
            await _apiClient.DeleteAsync($"reservations/{id}");
            TempData["SuccessMessage"] = "Reservation cancelled.";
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

public class ReservationListViewModel
{
    public PagedResult<ReservationDto> Result { get; set; } = new();
    public List<ReservationDto> Reservations { get; set; } = new();
    public string? StatusFilter { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 15;
    public string? ErrorMessage { get; set; }
}
