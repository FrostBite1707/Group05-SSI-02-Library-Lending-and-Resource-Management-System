using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using LibraryManagement.Web.Models;

namespace LibraryManagement.Web.Services;

/// <summary>
/// Attaches the JWT Bearer token from session and handles 401 Unauthorized responses centrally.
/// </summary>
public class AuthHeaderHandler : DelegatingHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuthHeaderHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        var token = session?.GetString(AuthSessionKeys.JwtToken);

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            if (session is not null)
            {
                AuthSessionKeys.Clear(session);
            }

            ApiErrorEnvelope? envelope = null;
            try
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!string.IsNullOrWhiteSpace(body))
                {
                    envelope = JsonSerializer.Deserialize<ApiErrorEnvelope>(body, JsonOptions);
                }
            }
            catch (JsonException)
            {
                // Ignore malformed error body and fall back to default 401 message.
            }

            envelope ??= new ApiErrorEnvelope
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized",
                Detail = "Your session has expired or is invalid. Please sign in again."
            };

            throw new UnauthorizedApiException(envelope);
        }

        return response;
    }
}
