using System.Net;
using System.Net.Http.Json;
using Bunit;
using Harv.Edc.Clients.Blazor;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Clients.Blazor.Authentication;
using Harv.Edc.Clients.Blazor.Branding;
using Harv.Edc.Clients.Blazor.Localization;
using Harv.Edc.Clients.Blazor.Pages;
using Harv.Edc.Clients.Blazor.Projects;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Harv.Edc.Api.Tests;

public sealed class LoginLanguageTests : BunitContext, IAsyncLifetime
{
    private readonly SiteLanguage _language;
    private readonly LoginSession _session = new();
    private readonly LoginTransport _transport = new();

    public LoginLanguageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.Setup<string>("harvLanguage.applyDefault", _ => true).SetResult("en");
        _language = new SiteLanguage(JSInterop.JSRuntime);
        var api = new Uri("https://example.test/");
        var http = new HttpClient(new ApiAuthorizationHandler(_session, api, _language) { InnerHandler = _transport }) { BaseAddress = api };
        Services.AddSingleton(http);
        Services.AddSingleton(_language);
        Services.AddSingleton(_session);
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Authentication.AuthClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Authentication.SetupState>();
        Services.AddSingleton<LoginClient>();
        Services.AddSingleton<SiteBranding>();
        Services.AddSingleton<AdministrationClient>();
        Services.AddSingleton<ProjectsClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Users.UsersClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Employees.EmployeesClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Documents.DocumentsClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Revisions.RevisionsClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Audit.AuditClient>();
        Services.AddMudServices();
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    [Fact]
    public void LoginRequest_SendsNewlySelectedLanguage()
    {
        var component = Render<Home>();
        component.Find("button[aria-label='Nederlands']").Click();
        Assert.Equal("Aanmeldlink verzenden", component.Find("button.login-button").TextContent.Trim());
        Assert.Contains("app-button-login", component.Find("button.login-button").ClassName);
        component.Find("input[type='email']").Change("person@example.test");
        component.Find("form").Submit();

        component.WaitForAssertion(() => Assert.Equal("nl", _transport.RequestLanguage));
        Assert.Contains("Controleer je e-mail", component.Find("[role='status']").TextContent);
    }

    [Fact]
    public void App_AppliesPublicThemeBeforeOpeningSettings()
    {
        var app = Render<App>();

        app.WaitForAssertion(() => Assert.NotEmpty(app.FindAll("input[type='email']")));
        var call = Assert.Single(JSInterop.Invocations, invocation => invocation.Identifier == "harvBranding.applyThemeColors");
        using var colors = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(call.Arguments[0]));
        Assert.Equal("#123456", colors.RootElement.GetProperty("text").GetString());
        Assert.Equal("#abcdef", colors.RootElement.GetProperty("panel").GetString());
        Assert.Equal("#654321", colors.RootElement.GetProperty("surface").GetString());
    }

    [Theory]
    [InlineData("nl", "en", "Aanmelden voltooien", "Overzicht")]
    [InlineData("en", "nl", "Complete sign in", "Overview")]
    public async Task LoginLink_TransfersLanguageThroughSignIn(string linkLanguage, string initialLanguage, string confirmation, string overview)
    {
        await _language.SetAsync(initialLanguage);
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/login?token=link-token&language={linkLanguage}");
        var app = Render<App>();

        app.WaitForAssertion(() => Assert.Equal(confirmation, app.Find("h1").TextContent));
        Assert.Equal(linkLanguage, _language.Current);
        app.Find(".login-confirmation button.login-button").Click();

        app.WaitForAssertion(() => Assert.True(_session.IsAuthenticated));
        app.WaitForAssertion(() => Assert.Equal(overview, app.Find("h1").TextContent));
        Assert.Equal(linkLanguage, _language.Current);
        Assert.Equal(linkLanguage, _transport.ExchangeLanguage);
        Assert.Equal("http://localhost/", Services.GetRequiredService<NavigationManager>().Uri);
        Assert.Contains(JSInterop.Invocations, invocation => invocation.Identifier == "harvLanguage.set" &&
            invocation.Arguments.Count == 1 && Equals(invocation.Arguments[0], linkLanguage));
        Assert.Contains(JSInterop.Invocations, invocation => invocation.Identifier == "history.replaceState" &&
            invocation.Arguments.Count == 3 && Equals(invocation.Arguments[2], "http://localhost/login"));
    }

    [Theory]
    [InlineData(null, "link-token")]
    [InlineData("fr", "link-token")]
    [InlineData("nl", null)]
    public async Task LoginLink_MissingOrUnsupportedLanguageDoesNotOverrideBrowser(string? linkLanguage, string? token)
    {
        await _language.SetAsync("en");
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(navigation.GetUriWithQueryParameters(new Dictionary<string, object?> { ["token"] = token, ["language"] = linkLanguage }));
        var component = Render<Login>();

        Assert.Equal("en", _language.Current);
        Assert.Equal("Complete sign in", component.Find("h1").TextContent);
    }

    [Fact]
    public async Task LoginLink_ExplicitLanguageChangeOnConfirmationIsPreserved()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/login?token=link-token&language=nl");
        var component = Render<Login>();
        component.WaitForAssertion(() => Assert.Equal("nl", _language.Current));
        component.Find("button[aria-label='English']").Click();
        component.Find("button.login-button").Click();

        component.WaitForAssertion(() => Assert.True(_session.IsAuthenticated));
        Assert.Equal("en", _language.Current);
        Assert.Equal("en", _transport.ExchangeLanguage);
    }

    private sealed class LoginTransport : HttpMessageHandler
    {
        public string? RequestLanguage { get; private set; }
        public string? ExchangeLanguage { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.AbsolutePath == "/api/branding")
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { companyName = "Example", themeText = "#123456", themePanel = "#abcdef", themeAccent = "#111111", themeSurface = "#654321", themeSurfaceText = "#222222" }) });
            if (request.RequestUri.AbsolutePath == "/api/auth/login-link")
            {
                RequestLanguage = request.Headers.AcceptLanguage.ToString();
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
            }
            if (request.RequestUri.AbsolutePath == "/api/auth/token")
            {
                ExchangeLanguage = request.Headers.AcceptLanguage.ToString();
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new { token = AdministrationTestTokens.Create("viewer"), expiresInSeconds = 600 })
                });
            }
            if (request.RequestUri.AbsolutePath == "/api/projects")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { projects = Array.Empty<object>(), totalCount = 0 }) });
            }
            if (request.RequestUri.AbsolutePath == "/api/auth/methods")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { loginLink = true, password = false, twoFactor = false }) });
            }
            if (request.RequestUri.AbsolutePath == "/api/users/me")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = Guid.NewGuid(), username = "viewer", email = "viewer@example.test", displayName = "Viewer", isActive = true, createdAtUtc = DateTimeOffset.UtcNow, employeeId = (Guid?)null, hasPassword = true, twoFactorEnabled = false }) });
            }
            throw new InvalidOperationException($"Unexpected request: {request.RequestUri.AbsolutePath}");
        }
    }
}
