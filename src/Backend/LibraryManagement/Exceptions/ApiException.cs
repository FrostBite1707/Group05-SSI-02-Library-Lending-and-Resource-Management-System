using System.Net;

namespace LibraryManagement.Exceptions;

public class ApiException : Exception
{
    public HttpStatusCode StatusCode { get; }
    public string Code { get; }

    public ApiException(HttpStatusCode statusCode, string code, string message)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public static ApiException BadRequest(string code, string message) =>
        new(HttpStatusCode.BadRequest, code, message);

    public static ApiException Unauthorized(string code, string message) =>
        new(HttpStatusCode.Unauthorized, code, message);

    public static ApiException Forbidden(string code, string message) =>
        new(HttpStatusCode.Forbidden, code, message);

    public static ApiException NotFound(string code, string message) =>
        new(HttpStatusCode.NotFound, code, message);

    public static ApiException Conflict(string code, string message) =>
        new(HttpStatusCode.Conflict, code, message);
}

