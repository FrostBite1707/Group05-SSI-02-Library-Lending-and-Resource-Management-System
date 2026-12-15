using LibraryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace LibraryManagement.Web.Filters;

/// <summary>
/// Restricts MVC controller or action access to authenticated users with one of the allowed roles.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class RequireRoleAttribute : Attribute, IAuthorizationFilter
{
    private readonly string[] _allowedRoles;

    public RequireRoleAttribute(params string[] allowedRoles)
    {
        _allowedRoles = allowedRoles;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var session = context.HttpContext.Session;
        var token = session.GetString(AuthSessionKeys.JwtToken);

        if (string.IsNullOrWhiteSpace(token))
        {
            var tempDataFactory = context.HttpContext.RequestServices
                .GetRequiredService<ITempDataDictionaryFactory>();
            var tempData = tempDataFactory.GetTempData(context.HttpContext);
            tempData["ErrorMessage"] = "Please sign in to access this page.";

            var returnUrl = HttpMethods.IsGet(context.HttpContext.Request.Method)
                ? context.HttpContext.Request.Path + context.HttpContext.Request.QueryString
                : null;

            context.Result = new RedirectToActionResult("Login", "Account", new { returnUrl });
            return;
        }

        if (_allowedRoles.Length == 0)
        {
            return;
        }

        var currentRole = AuthService.NormalizeRole(session.GetString(AuthSessionKeys.Role));
        var isAuthorized = _allowedRoles.Any(r =>
            string.Equals(AuthService.NormalizeRole(r), currentRole, StringComparison.OrdinalIgnoreCase));

        if (!isAuthorized)
        {
            context.Result = new RedirectToActionResult("AccessDenied", "Account", null);
        }
    }
}
