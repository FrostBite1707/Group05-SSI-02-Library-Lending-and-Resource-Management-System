using System.Net;
using System.Text.Json;
using LibraryManagement.DTOs;
using LibraryManagement.Exceptions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Middleware;

public class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ApiException ex)
        {
            await WriteErrorAsync(context, (int)ex.StatusCode, ex.Code, ex.Message);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Database update error on {Path}", context.Request.Path);
            var (status, code, message) = MapDbUpdateException(ex);
            await WriteErrorAsync(context, status, code, message);
        }
        catch (BadHttpRequestException ex)
        {
            await WriteErrorAsync(context, StatusCodes.Status400BadRequest, "INVALID_REQUEST", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception on {Path}", context.Request.Path);
            await WriteErrorAsync(
                context,
                StatusCodes.Status500InternalServerError,
                "INTERNAL_SERVER_ERROR",
                "An unexpected internal error occurred.");
        }
    }

    private static (int Status, string Code, string Message) MapDbUpdateException(DbUpdateException ex)
    {
        if (ex.InnerException is SqlException sqlEx)
        {
            return sqlEx.Number switch
            {
                2601 or 2627 => (StatusCodes.Status409Conflict, "DUPLICATE_RESOURCE", "A record with the same unique value already exists."),
                547 => (StatusCodes.Status409Conflict, "CONSTRAINT_VIOLATION", "The operation violates a database reference or check constraint."),
                _ => (StatusCodes.Status400BadRequest, "DATABASE_ERROR", "Unable to persist the requested changes.")
            };
        }

        return (StatusCodes.Status409Conflict, "DATABASE_CONFLICT", "The requested database change could not be completed.");
    }

    private static async Task WriteErrorAsync(HttpContext context, int status, string code, string message)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";

        var error = new ErrorResponse
        {
            Timestamp = DateTime.UtcNow,
            Status = status,
            Title = ResolveTitle(status),
            Code = code,
            Detail = message,
            Path = context.Request.Path.Value ?? string.Empty
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(error, JsonOptions));
    }

    private static string ResolveTitle(int status) => status switch
    {
        StatusCodes.Status400BadRequest => "Bad Request",
        StatusCodes.Status401Unauthorized => "Unauthorized",
        StatusCodes.Status403Forbidden => "Forbidden",
        StatusCodes.Status404NotFound => "Not Found",
        StatusCodes.Status409Conflict => "Conflict",
        _ => "Internal Server Error"
    };
}

