using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Web.Controllers;

public class AccountController : Controller
{
    private readonly IAuthService _authService;

    public AccountController(IAuthService authService)
    {
        _authService = authService;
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
