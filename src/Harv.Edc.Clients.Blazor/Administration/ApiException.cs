using System.Net;
using System.Text.Json;

namespace Harv.Edc.Clients.Blazor.Administration;

public sealed class ApiException(HttpStatusCode statusCode, string? detail = null)
    : Exception(detail ?? $"API request failed with HTTP {(int)statusCode}.")
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string? Detail { get; } = detail;

    public static async Task ThrowAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        string? detail = null;
        try
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (document.RootElement.TryGetProperty("detail", out var detailElement))
                detail = detailElement.GetString();
            if (detail is null && document.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                detail = string.Join(" ", errors.EnumerateObject()
                    .SelectMany(property => property.Value.EnumerateArray())
                    .Select(element => element.GetString()));
        }
        catch (Exception exception) when (exception is not OperationCanceledException) { }
        throw new ApiException(response.StatusCode, detail);
    }
}
