using System.Net.Http.Headers;
using Harv.Edc.Clients.Blazor.Localization;

namespace Harv.Edc.Clients.Blazor.Authentication;

public sealed class ApiAuthorizationHandler(LoginSession session, Uri apiBaseUri, SiteLanguage? language = null) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.RequestUri is { IsAbsoluteUri: true } uri &&
            uri.Scheme == apiBaseUri.Scheme && uri.Host == apiBaseUri.Host && uri.Port == apiBaseUri.Port)
        {
            if (request.Headers.Authorization is null && session.Token is { } token)
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (language is not null && request.Headers.AcceptLanguage.Count == 0)
                request.Headers.AcceptLanguage.Add(new StringWithQualityHeaderValue(language.Current));
        }

        return base.SendAsync(request, cancellationToken);
    }
}
