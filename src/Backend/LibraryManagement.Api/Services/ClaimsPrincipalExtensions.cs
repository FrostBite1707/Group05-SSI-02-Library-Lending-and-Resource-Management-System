using System.Security.Claims;
using LibraryManagement.Exceptions;

namespace LibraryManagement.Services;

public static class ClaimsPrincipalExtensions
{
    public static long GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");

        if (!long.TryParse(value, out var userId))
        {
            throw ApiException.Unauthorized("UNAUTHORIZED", "Authenticated user identifier is missing.");
        }

        return userId;
    }

    public static long? GetReaderId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue("reader_id");
        return long.TryParse(value, out var readerId) ? readerId : null;
    }

    public static bool IsReaderOnly(this ClaimsPrincipal principal) =>
        principal.IsInRole("READER") &&
        !principal.IsInRole("ADMINISTRATOR") &&
        !principal.IsInRole("LIBRARIAN") &&
        !principal.IsInRole("LIBRARY_MANAGER");
}

