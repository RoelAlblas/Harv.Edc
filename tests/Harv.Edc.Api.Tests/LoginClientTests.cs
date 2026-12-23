using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Harv.Edc.Clients.Blazor.Authentication;
using Harv.Edc.Clients.Blazor.Localization;
using Microsoft.JSInterop;

namespace Harv.Edc.Api.Tests;

public sealed class LoginClientTests
{
    [Fact]
    public async Task Exchange_SetsSessionAndSendsBearerOnlyToApi()
    {
        var session = new LoginSession();
        var requests = new List<(Uri? Uri, string? Authorization)>();
        var transport = new StubHandler(async request =>
        {
            requests.Add((request.RequestUri, request.Headers.Authorization?.ToString()));
            if (request.RequestUri?.AbsolutePath == "/api/auth/token")
            {
                using var content = await JsonDocument.ParseAsync(await request.Content!.ReadAsStreamAsync());
                Assert.Equal("link-token", content.RootElement.GetProperty("token").GetString());
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { token = AdministrationTestTokens.Create("admin"), expiresInSeconds = 600 }),
                };
            }
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var api = new Uri("https://api.example.test/");
        using var http = new HttpClient(new ApiAuthorizationHandler(session, api) { InnerHandler = transport }) { BaseAddress = api };
        var login = new LoginClient(http, session);

        Assert.True(await login.ExchangeAsync("link-token"));
        Assert.True(session.IsAuthenticated);
        using var apiResponse = await http.GetAsync("api/projects");
        using var otherResponse = await http.GetAsync("https://other.example.test/resource");
        Assert.Null(requests[0].Authorization);
        Assert.Equal($"Bearer {session.Token}", requests[1].Authorization);
        Assert.Null(requests[2].Authorization);
        session.SignOut();
        using var signedOutResponse = await http.GetAsync("api/projects");
        Assert.False(session.IsAuthenticated);
        Assert.Null(requests[3].Authorization);
    }

    [Fact]
    public async Task Exchange_RejectsUnauthorizedAndMalformedResponses()
    {
        var session = new LoginSession();
        var status = HttpStatusCode.Unauthorized;
        using var http = new HttpClient(new StubHandler(_ => Task.FromResult(new HttpResponseMessage(status)
        {
            Content = JsonContent.Create(new { token = "", expiresInSeconds = 0 }),
        }))) { BaseAddress = new Uri("https://api.example.test/") };
        var login = new LoginClient(http, session);

        Assert.False(await login.ExchangeAsync("invalid"));
        Assert.False(session.IsAuthenticated);
        status = HttpStatusCode.OK;
        await Assert.ThrowsAsync<InvalidOperationException>(() => login.ExchangeAsync("invalid"));
        Assert.False(session.IsAuthenticated);
    }

    [Fact]
    public async Task Exchange_InvalidJwtClearsPreviousSession()
    {
        using var session = new LoginSession();
        session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        using var http = new HttpClient(new StubHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { token = "invalid", expiresInSeconds = 600 })
        }))) { BaseAddress = new Uri("https://api.example.test/") };

        await Assert.ThrowsAsync<InvalidOperationException>(() => new LoginClient(http, session).ExchangeAsync("link"));
        Assert.False(session.IsAuthenticated);
        Assert.False(session.IsAdministrator);
    }

    [Fact]
    public async Task Language_IsSentOnlyToApiAndDoesNotOverrideExplicitHeader()
    {
        var language = new SiteLanguage(new StubJsRuntime());
        await language.SetAsync("nl");
        var headers = new List<string>();
        var transport = new StubHandler(request =>
        {
            headers.Add(request.Headers.AcceptLanguage.ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });
        var api = new Uri("https://api.example.test/");
        using var http = new HttpClient(new ApiAuthorizationHandler(new LoginSession(), api, language) { InnerHandler = transport }) { BaseAddress = api };

        using var first = await http.GetAsync("api/projects");
        using var other = await http.GetAsync("https://other.example.test/");
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/projects");
        request.Headers.AcceptLanguage.ParseAdd("en");
        using var explicitLanguage = await http.SendAsync(request);

        Assert.Equal(new[] { "nl", "", "en" }, headers);
    }

    [Fact]
    public async Task ConcurrentUnauthorizedRequests_RefreshOnce()
    {
        var session = new LoginSession();
        var stale = AdministrationTestTokens.Create("admin");
        var fresh = AdministrationTestTokens.Create("admin");
        session.SignIn(stale, 600);
        var refreshCalls = 0;
        var transport = new StubHandler(async request =>
        {
            if (request.RequestUri?.AbsolutePath == "/api/auth/refresh")
            {
                Interlocked.Increment(ref refreshCalls);
                await Task.Delay(100);
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { token = fresh, expiresInSeconds = 600 }),
                };
            }
            return new HttpResponseMessage(request.Headers.Authorization?.Parameter == fresh
                ? HttpStatusCode.OK
                : HttpStatusCode.Unauthorized);
        });
        var api = new Uri("https://api.example.test/");
        using var http = new HttpClient(new ApiAuthorizationHandler(session, api) { InnerHandler = transport }) { BaseAddress = api };

        var responses = await Task.WhenAll(http.GetAsync("api/projects/1"), http.GetAsync("api/projects/2"));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(1, refreshCalls);
        Assert.Equal(fresh, session.Token);
    }

    private sealed class StubJsRuntime : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => ValueTask.FromResult(default(TValue)!);
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => ValueTask.FromResult(default(TValue)!);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }
}
