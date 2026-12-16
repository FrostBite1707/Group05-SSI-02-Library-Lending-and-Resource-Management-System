using LibraryManagement.Web.Filters;
using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Web.Controllers;

[RequireRole("Administrator")]
public class UsersController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly IAuthService _authService;

    public UsersController(IApiClient apiClient, IAuthService authService)
    {
        _apiClient = apiClient;
        _authService = authService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var vm = new UserListViewModel
        {
            Page = page,
            PageSize = pageSize,
            CurrentUserId = _authService.GetCurrentUser().UserId
        };

        try
        {
            vm.Result = await _apiClient.GetPagedAsync<UserDto>($"users?page={page}&pageSize={pageSize}");
            vm.Users = vm.Result.Items;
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
    public async Task<IActionResult> Create(CreateUserModel model)
    {
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));
            TempData["ErrorMessage"] = firstError ?? "Invalid user details.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await _apiClient.PostAsync<object, UserDto>("users", new
            {
                username = model.Username.Trim(),
                fullName = model.FullName.Trim(),
                email = model.Email.Trim(),
                password = model.Password,
                roleName = model.RoleName.Trim().ToUpperInvariant()
            });
            TempData["SuccessMessage"] = $"User '{model.Username.Trim()}' created successfully.";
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
    public async Task<IActionResult> UpdateRole(long id, string roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName))
        {
            TempData["ErrorMessage"] = "Role is required.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await _apiClient.PutAsync<object, UserDto>($"users/{id}/role", new
            {
                roleName = roleName.Trim()
            });
            TempData["SuccessMessage"] = $"Updated role for user #{id} to {roleName}.";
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
    public async Task<IActionResult> UpdateStatus(long id, bool isActive)
    {
        try
        {
            await _apiClient.PutAsync<object, UserDto>($"users/{id}/status", new
            {
                isActive
            });
            TempData["SuccessMessage"] = $"User #{id} is now {(isActive ? "active" : "inactive")}.";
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
