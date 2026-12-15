namespace LibraryManagement.Web.Models;

/// <summary>
/// Unified camelCase error envelope returned by the Backend API.
/// </summary>
public class ApiErrorEnvelope
{
    public int Status { get; set; }
    public string? Title { get; set; }
    public string? Detail { get; set; }
    public string? Message { get; set; }
    public List<ApiFieldError>? Errors { get; set; }
    public List<ApiFieldError>? FieldErrors { get; set; }

    public string DisplayMessage =>
        !string.IsNullOrWhiteSpace(Detail) ? Detail :
        !string.IsNullOrWhiteSpace(Message) ? Message :
        !string.IsNullOrWhiteSpace(Title) ? Title :
        "An unexpected API error occurred.";

    public IReadOnlyList<ApiFieldError> AllErrors =>
        Errors is { Count: > 0 } ? Errors :
        FieldErrors is { Count: > 0 } ? FieldErrors :
        Array.Empty<ApiFieldError>();
}

public class ApiFieldError
{
    public string? Field { get; set; }
    public string? Message { get; set; }
    public int? Line { get; set; }
    public int? Column { get; set; }
    public string? Severity { get; set; }
}

public class ApiException : Exception
{
    public int StatusCode { get; }
    public ApiErrorEnvelope Error { get; }

    public ApiException(int statusCode, ApiErrorEnvelope error)
        : base(error.DisplayMessage)
    {
        StatusCode = statusCode;
        Error = error;
    }
}

/// <summary>
/// Thrown when the Backend returns 401 Unauthorized so the global filter can clear session and redirect to login.
/// Intentionally does NOT inherit from ApiException so controller catch (ApiException) blocks do not swallow 401s.
/// </summary>
public class UnauthorizedApiException : Exception
{
    public int StatusCode => StatusCodes.Status401Unauthorized;
    public ApiErrorEnvelope Error { get; }

    public UnauthorizedApiException(ApiErrorEnvelope error)
        : base(error.DisplayMessage)
    {
        Error = error;
    }
}
