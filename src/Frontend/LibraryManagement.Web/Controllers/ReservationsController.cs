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
    public async Task<IActionResult> Index()
    {
        var vm = new ReservationListViewModel();
        try
        {
            vm.Reservations = await _apiClient.GetAsync<List<ReservationDto>>("reservations") ?? new();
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
    public async Task<IActionResult> Create(int? readerId, int bookId)
    {
        if (bookId <= 0)
        {
            TempData["ErrorMessage"] = "Valid Book ID is required.";
            return RedirectToAction(nameof(Index));
        }

        var currentUser = _authService.GetCurrentUser();
        var effectiveReaderId = currentUser.Role == "Reader"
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
    public async Task<IActionResult> Cancel(int id)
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
    public List<ReservationDto> Reservations { get; set; } = new();
    public string? ErrorMessage { get; set; }
}
