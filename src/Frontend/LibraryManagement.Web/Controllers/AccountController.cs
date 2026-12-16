using LibraryManagement.Web.Filters;
using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Web.Controllers;

public class AccountController : Controller
{
    private readonly IAuthService _authService;
    private readonly IApiClient _apiClient;

    public AccountController(IAuthService authService, IApiClient apiClient)
    {
        _authService = authService;
        _apiClient = apiClient;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (_authService.GetCurrentUser().IsAuthenticated)
        {
            return RedirectToAction("Index", "Home");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginRequestModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginRequestModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _authService.LoginAsync(model);
            TempData["SuccessMessage"] = $"Welcome back, {model.Username}!";

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }
        catch (UnauthorizedApiException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Error.DisplayMessage);
            return View(model);
        }
        catch (ApiException ex)
        {
            AddApiErrorsToModelState(ex);
            return View(model);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "Unable to reach the Backend API server. Please try again later.");
            return View(model);
        }
        catch (TaskCanceledException)
        {
            ModelState.AddModelError(string.Empty, "The Backend API request timed out. Please try again.");
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (_authService.GetCurrentUser().IsAuthenticated)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterRequestModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterRequestModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var result = await _authService.RegisterAsync(model);
            if (!string.IsNullOrWhiteSpace(result.Token))
            {
                TempData["SuccessMessage"] = "Registration successful! You are now signed in.";
                return RedirectToAction("Index", "Home");
            }

            TempData["SuccessMessage"] = "Registration successful! Please sign in.";
            return RedirectToAction(nameof(Login));
        }
        catch (UnauthorizedApiException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Error.DisplayMessage);
            return View(model);
        }
        catch (ApiException ex)
        {
            AddApiErrorsToModelState(ex);
            return View(model);
        }
        catch (HttpRequestException)
        {
            ModelState.AddModelError(string.Empty, "Unable to reach the Backend API server. Please try again later.");
            return View(model);
        }
        catch (TaskCanceledException)
        {
            ModelState.AddModelError(string.Empty, "The Backend API request timed out. Please try again.");
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        _authService.Logout();
        TempData["SuccessMessage"] = "You have been signed out.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [RequireRole("Administrator", "Librarian", "LibraryManager", "Reader")]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var sessionUser = _authService.GetCurrentUser();
        var vm = new ProfileViewModel
        {
            SessionUser = sessionUser
        };

        try
        {
            vm.User = await _apiClient.GetAsync<UserDto>("auth/me", cancellationToken);

            // Load linked reader profile when the account has a ReaderId.
            if (vm.User?.ReaderId.HasValue == true || sessionUser.ReaderId.HasValue)
            {
                try
                {
                    vm.Reader = await _apiClient.GetAsync<ReaderDto>("readers/me", cancellationToken);
                }
                catch (ApiException)
                {
                    // Non-fatal if the account has no linked reader profile.
                }
            }
        }
        catch (ApiException ex)
        {
            vm.ErrorMessage = ex.Error.DisplayMessage;
        }
        catch (HttpRequestException)
        {
            vm.ErrorMessage = "Unable to reach the Backend API server. Please try again later.";
        }
        catch (TaskCanceledException)
        {
            vm.ErrorMessage = "The Backend API request timed out. Please try again.";
        }

        return View(vm);
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private void AddApiErrorsToModelState(ApiException ex)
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
