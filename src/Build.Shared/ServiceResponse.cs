using System.Net.Http.Json;
using System.Text.Json;

namespace Build.Shared;

public sealed class ServiceException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public static class ServiceResponse
{
    public static async Task<T> ReadJsonAsync<T>(Task<HttpResponseMessage> request, string service, CancellationToken ct)
    {
        using HttpResponseMessage response = await CheckAsync(request, service, ct);
        try
        {
            T? body = await response.Content.ReadFromJsonAsync<T>(ct);
            return body ?? throw new JsonException();
        }
        catch (JsonException)
        {
            throw new ServiceException(502, $"Сервис {service} вернул некорректный JSON.");
        }
    }

    public static async Task<byte[]> ReadFileAsync(Task<HttpResponseMessage> request, string service, CancellationToken ct)
    {
        using HttpResponseMessage response = await CheckAsync(request, service, ct);
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    private static async Task<HttpResponseMessage> CheckAsync(
        Task<HttpResponseMessage> request, string service, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await request;
        }
        catch (HttpRequestException)
        {
            throw new ServiceException(503, $"Сервис {service} недоступен.");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new ServiceException(504, $"Сервис {service} не ответил вовремя.");
        }

        if (response.IsSuccessStatusCode)
            return response;

        using (response)
        {
            int status = (int)response.StatusCode;
            if (status is not (400 or 404 or 413 or 502 or 503 or 504))
                throw new ServiceException(502, $"Ошибка сервиса {service} (HTTP {status}).");

            string? detail = await ReadErrorAsync(response, ct);
            throw new ServiceException(status, detail ?? $"Сервис {service} вернул HTTP {status}.");
        }
    }

    private static async Task<string?> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.Content.Headers.ContentType?.MediaType != "application/problem+json")
            return null;

        try
        {
            ApiError? error = await response.Content.ReadFromJsonAsync<ApiError>(ct);
            return error?.Detail;
        }
        catch (JsonException)
        {
            // у ответа всё равно есть код ошибки
            return null;
        }
    }

    private sealed record ApiError(string? Detail);
}
