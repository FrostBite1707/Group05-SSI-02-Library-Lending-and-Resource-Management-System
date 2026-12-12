using LibraryManagement.Web.Models;
using LibraryManagement.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace LibraryManagement.Web.Filters;

/// <summary>
/// Redirects any controller action to /Account/Login when the Backend rejects the JWT token with 401.
/// </summary>
public class UnauthorizedExceptionFilter : IExceptionFilter
{
    private readonly ITempDataDictionaryFactory _tempDataFactory;

    public UnauthorizedExceptionFilter(ITempDataDictionaryFactory tempDataFactory)
    {
        _tempDataFactory = tempDataFactory;
    }

    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not UnauthorizedApiException unauthorizedEx)
        {
            return;
        }

        AuthSessionKeys.Clear(context.HttpContext.Session);

        var tempData = _tempDataFactory.GetTempData(context.HttpContext);
        tempData["ErrorMessage"] = unauthorizedEx.Error.DisplayMessage;

        context.Result = new RedirectToActionResult("Login", "Account", null);
        context.ExceptionHandled = true;
    }
}
