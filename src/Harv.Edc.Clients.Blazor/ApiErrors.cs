using System.Net;
using System.Text.Json;
using Harv.Edc.Clients.Blazor.Administration;

namespace Harv.Edc.Clients.Blazor;

public static class ApiErrors
{
    public static bool IsRequestFailure(Exception exception) =>
        exception is ApiException or HttpRequestException or TaskCanceledException or JsonException;

    public static string ErrorKey(Exception exception) => exception switch
    {
        ApiException { StatusCode: HttpStatusCode.Forbidden } => "Forbidden",
        ApiException { StatusCode: HttpStatusCode.Unauthorized } => "SessionExpired",
        ApiException { StatusCode: HttpStatusCode.NotFound } => "NotFound",
        _ => "AdministrationError"
    };

    public static bool IsNotFound(Exception exception) =>
        exception is ApiException { StatusCode: HttpStatusCode.NotFound };

    public static string DetailOr(Exception exception, string fallback) =>
        exception is ApiException { Detail: { } detail } ? detail : fallback;
}
