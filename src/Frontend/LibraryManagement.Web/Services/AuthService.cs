using LibraryManagement.Web.Models;

namespace LibraryManagement.Web.Services;

public interface IAuthService
{
    Task<AuthResponseModel> LoginAsync(LoginRequestModel request, CancellationToken cancellationToken = default);
    Task<AuthResponseModel> RegisterAsync(RegisterRequestModel request, CancellationToken cancellationToken = default);
    void Logout();
    CurrentUserInfo GetCurrentUser();
}

/// <summary>
/// Manages authentication calls to the Backend API and stores JWT/user context in ASP.NET Core Session.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IApiClient _apiClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuthService(IApiClient apiClient, IHttpContextAccessor httpContextAccessor)
    {
        _apiClient = apiClient;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<AuthResponseModel> LoginAsync(
        LoginRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var response = await _apiClient.PostAsync<LoginRequestModel, AuthResponseModel>(
            "auth/login",
            request,
            cancellationToken)
            ?? throw new InvalidOperationException("Empty login response from API.");

        SaveSession(response);
        return response;
    }

    public async Task<AuthResponseModel> RegisterAsync(
        RegisterRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var response = await _apiClient.PostAsync<RegisterRequestModel, AuthResponseModel>(
            "auth/register",
            request,
            cancellationToken)
            ?? throw new InvalidOperationException("Empty register response from API.");

        if (!string.IsNullOrWhiteSpace(response.Token))
        {
            SaveSession(response);
        }

        return response;
    }

    public void Logout()
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        if (session is not null)
        {
            AuthSessionKeys.Clear(session);
        }
    }

    public CurrentUserInfo GetCurrentUser()
    {
        var session = _httpContextAccessor.HttpContext?.Session;
        var token = session?.GetString(AuthSessionKeys.JwtToken);

        if (session is null || string.IsNullOrWhiteSpace(token))
        {
            return new CurrentUserInfo { IsAuthenticated = false };
        }

        return new CurrentUserInfo
        {
            IsAuthenticated = true,
            UserId = session.GetInt32(AuthSessionKeys.UserId) ?? 0,
            Username = session.GetString(AuthSessionKeys.Username) ?? string.Empty,
            Email = session.GetString(AuthSessionKeys.Email) ?? string.Empty,
            Role = session.GetString(AuthSessionKeys.Role) ?? string.Empty,
            ReaderId = session.GetInt32(AuthSessionKeys.ReaderId)
        };
    }

    private void SaveSession(AuthResponseModel auth)
    {
        var session = _httpContextAccessor.HttpContext?.Session
            ?? throw new InvalidOperationException("HttpContext session is not available.");

        session.SetString(AuthSessionKeys.JwtToken, auth.Token);
        session.SetInt32(AuthSessionKeys.UserId, auth.User.Id);
        session.SetString(AuthSessionKeys.Username, auth.User.Username);
        session.SetString(AuthSessionKeys.Email, auth.User.Email);
        session.SetString(AuthSessionKeys.Role, NormalizeRole(auth.User.Role));

        if (auth.User.ReaderId.HasValue)
        {
            session.SetInt32(AuthSessionKeys.ReaderId, auth.User.ReaderId.Value);
        }
        else
        {
            session.Remove(AuthSessionKeys.ReaderId);
        }
    }

    public static string NormalizeRole(string? role) =>
        role?.Trim().ToUpperInvariant() switch
        {
            "ADMINISTRATOR" => "Administrator",
            "LIBRARIAN" => "Librarian",
            "READER" => "Reader",
            "LIBRARYMANAGER" or "LIBRARY_MANAGER" => "LibraryManager",
            _ => role?.Trim() ?? string.Empty
        };
}
