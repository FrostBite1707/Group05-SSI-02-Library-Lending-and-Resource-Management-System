using System.Net.Http.Json;
using System.Text.Json;
using LibraryManagement.Web.Models;

namespace LibraryManagement.Web.Services;

public interface IApiClient
{
    Task<T?> GetAsync<T>(string relativePath, CancellationToken cancellationToken = default);
    Task<TResponse?> PostAsync<TRequest, TResponse>(string relativePath, TRequest payload, CancellationToken cancellationToken = default);
    Task<TResponse?> PutAsync<TRequest, TResponse>(string relativePath, TRequest payload, CancellationToken cancellationToken = default);
    Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default);
}

/// <summary>
/// Typed HttpClient wrapper that serializes camelCase JSON and parses unified API error envelopes.
/// </summary>
public class ApiClient : IApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient;

    public ApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<T?> GetAsync<T>(string relativePath, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(NormalizePath(relativePath), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
    }

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(
        string relativePath,
        TRequest payload,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(NormalizePath(relativePath), payload, JsonOptions, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        if (response.Content.Headers.ContentLength == 0)
        {
            return default;
        }

        return await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
    }

    public async Task<TResponse?> PutAsync<TRequest, TResponse>(
        string relativePath,
        TRequest payload,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PutAsJsonAsync(NormalizePath(relativePath), payload, JsonOptions, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        if (response.Content.Headers.ContentLength == 0)
        {
            return default;
        }

        return await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions, cancellationToken);
    }

    public async Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync(NormalizePath(relativePath), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    private static string NormalizePath(string relativePath) =>
        relativePath.TrimStart('/');

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        ApiErrorEnvelope? envelope = null;
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                envelope = JsonSerializer.Deserialize<ApiErrorEnvelope>(body, JsonOptions);
            }
            catch (JsonException)
            {
                // Fall back to raw status text when the server returns non-JSON content.
            }
        }

        envelope ??= new ApiErrorEnvelope
        {
            Status = (int)response.StatusCode,
            Title = response.ReasonPhrase ?? "API Error",
            Detail = string.IsNullOrWhiteSpace(body)
                ? $"Request failed with status {(int)response.StatusCode}."
                : body
        };

        if (envelope.Status == 0)
        {
            envelope.Status = (int)response.StatusCode;
        }

        throw new ApiException((int)response.StatusCode, envelope);
    }
}
