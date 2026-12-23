using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Harv.Edc.Clients.Blazor.Localization;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace Harv.Edc.Clients.Blazor.Authentication;

public sealed class ApiAuthorizationHandler(LoginSession session, Uri apiBaseUri, SiteLanguage? language = null) : DelegatingHandler
{
    private static readonly Uri RefreshUri = new("api/auth/refresh", UriKind.Relative);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var authenticated = request.Headers.Authorization is not null;
        if (IsApiRequest(request))
        {
            request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
            if (request.Headers.Authorization is null && session.Token is { } token)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                authenticated = true;
            }
            if (language is not null && request.Headers.AcceptLanguage.Count == 0)
                request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue(language.Current));
        }

        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized || !authenticated || IsAuthEndpoint(request.RequestUri))
            return response;

        var failedToken = request.Headers.Authorization?.Parameter;
        bool refreshed;
        await session.RefreshLock.WaitAsync(cancellationToken);
        try
        {
            refreshed = (failedToken is not null && session.Token is { } current
                         && !string.Equals(current, failedToken, StringComparison.Ordinal))
                        || await TryRefreshAsync(cancellationToken);
        }
        finally
        {
            session.RefreshLock.Release();
        }

        if (refreshed)
        {
            response.Dispose();
            var retry = await CloneAsync(request, cancellationToken);
            if (session.Token is { } fresh)
                retry.Headers.Authorization = new AuthenticationHeaderValue("Bearer", fresh);
            return await base.SendAsync(retry, cancellationToken);
        }

        session.SignOut();
        return response;
    }

    private bool IsApiRequest(HttpRequestMessage request) =>
        request.RequestUri is { IsAbsoluteUri: true } uri &&
        uri.Scheme == apiBaseUri.Scheme && uri.Host == apiBaseUri.Host && uri.Port == apiBaseUri.Port;

    private bool IsAuthEndpoint(Uri? uri) =>
        uri is not null && uri.AbsolutePath.StartsWith("/api/auth/", StringComparison.OrdinalIgnoreCase);

    private async Task<bool> TryRefreshAsync(CancellationToken cancellationToken)
    {
        using var refresh = new HttpRequestMessage(HttpMethod.Post, new Uri(apiBaseUri, RefreshUri));
        refresh.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        using var response = await base.SendAsync(refresh, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return false;

        var result = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
        if (result?.Token is not { } token || result.ExpiresInSeconds <= 0)
            return false;

        session.SignIn(token, result.ExpiresInSeconds);
        return true;
    }

    private static async Task<HttpRequestMessage> CloneAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri) { Version = request.Version };
        if (request.Content is not null)
        {
            clone.Content = new ByteArrayContent(await request.Content.ReadAsByteArrayAsync(cancellationToken));
            foreach (var header in request.Content.Headers)
                clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
        foreach (var header in request.Headers)
            clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        clone.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        return clone;
    }

    private sealed record TokenResponse(string? Token, int ExpiresInSeconds);
}
