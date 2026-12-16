using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LibraryManagement.Web.Models;
using Microsoft.AspNetCore.Http;

namespace LibraryManagement.Web.Services;

public interface IApiClient
{
    Task<T?> GetAsync<T>(string relativePath, CancellationToken cancellationToken = default);
    Task<PagedResult<T>> GetPagedAsync<T>(string relativePath, CancellationToken cancellationToken = default);
    Task<(byte[] Content, string ContentType, string? FileName)> GetBytesAsync(string relativePath, CancellationToken cancellationToken = default);
    Task<TResponse?> PostAsync<TRequest, TResponse>(string relativePath, TRequest payload, CancellationToken cancellationToken = default);
    Task<TResponse?> PostMultipartAsync<TResponse>(string relativePath, IFormFile file, string fieldName = "file", CancellationToken cancellationToken = default);
    Task<TResponse?> PutAsync<TRequest, TResponse>(string relativePath, TRequest payload, CancellationToken cancellationToken = default);
    Task<TResponse?> PatchAsync<TRequest, TResponse>(string relativePath, TRequest payload, CancellationToken cancellationToken = default);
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
        return await ReadJsonOrDefaultAsync<T>(response, cancellationToken);
    }

    public async Task<PagedResult<T>> GetPagedAsync<T>(string relativePath, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(NormalizePath(relativePath), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(body))
        {
            return new PagedResult<T>();
        }

        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.ValueKind == JsonValueKind.Array)
        {
            var items = JsonSerializer.Deserialize<List<T>>(body, JsonOptions) ?? new List<T>();
            return new PagedResult<T>
            {
                Items = items,
                Page = 0,
                Size = items.Count > 0 ? items.Count : 10,
                TotalItems = items.Count,
                TotalPages = items.Count > 0 ? 1 : 0
            };
        }

        return JsonSerializer.Deserialize<PagedResult<T>>(body, JsonOptions) ?? new PagedResult<T>();
    }

    /// <summary>
    /// Downloads raw binary/text content (e.g., XML, CSV, JSON exports) while preserving error envelope handling.
    /// </summary>
    public async Task<(byte[] Content, string ContentType, string? FileName)> GetBytesAsync(
        string relativePath,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(NormalizePath(relativePath), cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";
        var disposition = response.Content.Headers.ContentDisposition;
        var fileName = disposition?.FileNameStar ?? disposition?.FileName?.Trim('"');

        return (bytes, contentType, fileName);
    }

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(
        string relativePath,
        TRequest payload,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(NormalizePath(relativePath), payload, JsonOptions, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonOrDefaultAsync<TResponse>(response, cancellationToken);
    }

    /// <summary>
    /// Uploads a file as multipart/form-data and deserializes the JSON response or throws ApiException on failure.
    /// </summary>
    public async Task<TResponse?> PostMultipartAsync<TResponse>(
        string relativePath,
        IFormFile file,
        string fieldName = "file",
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);

        await using var stream = file.OpenReadStream();
        using var formContent = new MultipartFormDataContent();
        using var fileContent = new StreamContent(stream);

        var mediaType = string.IsNullOrWhiteSpace(file.ContentType)
            ? "application/octet-stream"
            : file.ContentType;
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(mediaType);

        var safeFileName = Path.GetFileName(file.FileName);
        formContent.Add(fileContent, fieldName, string.IsNullOrWhiteSpace(safeFileName) ? "upload.xml" : safeFileName);

        using var response = await _httpClient.PostAsync(NormalizePath(relativePath), formContent, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonOrDefaultAsync<TResponse>(response, cancellationToken);
    }

    public async Task<TResponse?> PutAsync<TRequest, TResponse>(
        string relativePath,
        TRequest payload,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PutAsJsonAsync(NormalizePath(relativePath), payload, JsonOptions, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonOrDefaultAsync<TResponse>(response, cancellationToken);
    }

    public async Task<TResponse?> PatchAsync<TRequest, TResponse>(
        string relativePath,
        TRequest payload,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Patch, NormalizePath(relativePath))
        {
            Content = JsonContent.Create(payload, options: JsonOptions)
        };
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadJsonOrDefaultAsync<TResponse>(response, cancellationToken);
    }

    private static async Task<T?> ReadJsonOrDefaultAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
        {
            return default;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(body))
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(body, JsonOptions);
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
