using System.Net;
using System.Net.Http.Json;
using Bunit;
using Harv.Edc.Clients.Blazor.Authentication;
using Harv.Edc.Clients.Blazor.Branding;
using Harv.Edc.Clients.Blazor.Layout;
using Harv.Edc.Clients.Blazor.Localization;
using Harv.Edc.Clients.Blazor.Pages;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Harv.Edc.Api.Tests;

public sealed class SettingsPageTests : BunitContext, IAsyncLifetime
{
    private readonly LoginSession _session = new();
    private readonly SettingsTransport _transport = new();
    private readonly SiteLanguage _language;
    private readonly SiteBranding _branding;

    public SettingsPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.Setup<string>("harvLanguage.setDefault", _ => true).SetResult("nl");
        var http = new HttpClient(_transport) { BaseAddress = new Uri("https://example.test/") };
        _language = new SiteLanguage(JSInterop.JSRuntime);
        _branding = new SiteBranding(http);
        Services.AddSingleton(http);
        Services.AddSingleton(_language);
        Services.AddSingleton(_branding);
        Services.AddSingleton(_session);
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Authentication.AuthClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Authentication.SetupState>();
        Services.AddSingleton<SettingsClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Users.UsersClient>();
        Services.AddMudServices();
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    [Fact]
    public async Task Admin_CanEditSettingsAndRefreshSidebarInDutch()
    {
        await _language.SetAsync("nl");
        _branding.SetCompanyName("Old name");
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var layout = Render<MainLayout>();
        var page = Render<Settings>();
        page.WaitForAssertion(() => Assert.Equal("Old name", page.Find("#company-name").GetAttribute("value")));
        Assert.Equal("Instellingen", page.Find("h1").TextContent);
        Assert.Equal("Bedrijfsnaam", page.Find("label[for='company-name']").TextContent);
        Assert.Null(page.Find("#company-name").GetAttribute("aria-describedby"));
        Assert.Empty(page.FindAll("form button[type='submit']"));
        Assert.Contains("app-button-inverse", layout.Find(".application-signout").ClassName);
        page.Find("#company-name").Change("New name");
        page.Find("#favicon-url").Change("https://example.test/icon.png");
        page.Find("#background-url").Change("https://example.test/background.jpg");
        page.Find("#default-language").Change("nl");
        page.Find("#theme-panel").Change("#123456");
        page.WaitForAssertion(() => Assert.Equal("New name", _branding.CompanyName));
        layout.WaitForAssertion(() => Assert.Equal("New name", layout.Find(".company-name").TextContent));
        Assert.Equal("Instellingen opgeslagen.", page.Find("[role='status']").TextContent);
        Assert.Equal("New name", _transport.SavedName);
        Assert.Equal("https://example.test/icon.png", _branding.FaviconUrl);
        Assert.Equal("https://example.test/background.jpg", _branding.LoginBackgroundUrl);
        Assert.Equal("nl", _branding.DefaultLanguage);
        Assert.Contains(JSInterop.Invocations, call => call.Identifier == "harvBranding.apply" && Equals(call.Arguments[0], _branding.FaviconUrl) && Equals(call.Arguments[1], _branding.LoginBackgroundUrl));
        var themeCall = JSInterop.Invocations.Last(call => call.Identifier == "harvBranding.applyThemeColors");
        using var colors = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(themeCall.Arguments[0]));
        Assert.Equal("#123456", colors.RootElement.GetProperty("panel").GetString());
    }

    [Fact]
    public void ResetTheme_UsesStylesheetDefaultsAndSavesImmediately()
    {
        var defaults = new[] { "#010101", "#020202", "#030303", "#040404", "#050505" };
        JSInterop.Setup<string[]>("harvBranding.getDefaultThemeColors", _ => true).SetResult(defaults);
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var page = Render<Settings>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("form")));
        page.Find("#company-name").Change("Unchanged company");
        Assert.Empty(page.FindAll("form button[type='submit']"));
        Assert.Empty(page.FindAll("#reset-theme-hint"));
        page.Find("button.app-button-secondary").Click();
        page.WaitForAssertion(() => Assert.Equal(_language["SettingsSaved"], page.Find("[role='status']").TextContent));
        var fields = new[] { "theme-text", "theme-panel", "theme-accent", "theme-surface", "theme-page" };
        var properties = new[] { "themeText", "themePanel", "themeAccent", "themeSurface", "themePage" };
        for (var index = 0; index < fields.Length; index++)
        {
            Assert.Equal(defaults[index], page.Find($"#{fields[index]}").GetAttribute("value"));
            Assert.Equal(defaults[index], _transport.SavedSettings![properties[index]]);
        }
        Assert.Equal("Unchanged company", page.Find("#company-name").GetAttribute("value"));
        Assert.Equal("Unchanged company", _transport.SavedName);
        Assert.Contains(JSInterop.Invocations, call => call.Identifier == "harvBranding.applyThemeColors");
    }

    [Fact]
    public void ResetTheme_InvalidFormDoesNotSave()
    {
        JSInterop.Setup<string[]>("harvBranding.getDefaultThemeColors", _ => true).SetResult(Enumerable.Repeat("#123456", 5).ToArray());
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var page = Render<Settings>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("form")));
        page.Find("#company-name").Change(" ");
        page.Find("button.app-button-secondary").Click();
        page.WaitForAssertion(() => Assert.Contains("Enter a company name", page.Find("[role='alert']").TextContent));
        Assert.Null(_transport.SavedName);
    }

    [Fact]
    public void ResetTheme_SaveFailureIsAnnounced()
    {
        JSInterop.Setup<string[]>("harvBranding.getDefaultThemeColors", _ => true).SetResult(Enumerable.Repeat("#123456", 5).ToArray());
        _transport.PutStatus = HttpStatusCode.Forbidden;
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var page = Render<Settings>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("form")));
        page.Find("button.app-button-secondary").Click();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("[role='alert']")));
        Assert.Empty(page.FindAll("[role='status']"));
        Assert.DoesNotContain(JSInterop.Invocations, call => call.Identifier == "harvBranding.applyThemeColors");
    }

    [Fact]
    public void ResetTheme_InvalidDefaultsAreReportedWithoutChangingFields()
    {
        JSInterop.Setup<string[]>("harvBranding.getDefaultThemeColors", _ => true).SetResult(["invalid"]);
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var page = Render<Settings>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("form")));
        page.Find("#theme-panel").Change("#123456");
        page.Find("button.app-button-secondary").Click();
        page.WaitForAssertion(() => Assert.Contains(_language["ResetThemeFailed"], page.Find("[role='alert']").TextContent));
        Assert.Equal("#123456", page.Find("#theme-panel").GetAttribute("value"));
        Assert.Equal("#123456", _transport.SavedSettings!["themePanel"]);
    }

    [Fact]
    public void DarkThemeTab_SwitchesFieldsAndSavesDarkColors()
    {
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var page = Render<Settings>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("form")));
        Assert.NotEmpty(page.FindAll("#theme-panel"));
        Assert.Empty(page.FindAll("#theme-dark-panel"));

        page.Find("#theme-tab-dark").Click();
        Assert.Equal("true", page.Find("#theme-tab-dark").GetAttribute("aria-selected"));
        Assert.Empty(page.FindAll("#theme-panel"));
        var fields = new[] { "theme-dark-text", "theme-dark-panel", "theme-dark-accent", "theme-dark-surface", "theme-dark-page" };
        foreach (var field in fields)
            Assert.NotEmpty(page.FindAll($"#{field}"));
        page.Find("#theme-dark-panel").Change("#123456");
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("[role='status']")));
        Assert.Equal("#123456", _transport.SavedSettings!["themeDarkPanel"]);
        var themeCall = JSInterop.Invocations.Last(call => call.Identifier == "harvBranding.applyThemeColors");
        using var colors = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(themeCall.Arguments[0]));
        Assert.Equal("#123456", colors.RootElement.GetProperty("dark").GetProperty("panel").GetString());
    }

    [Fact]
    public void DarkThemeReset_UsesDarkStylesheetDefaults()
    {
        var defaults = new[] { "#0a0a0a", "#0b0b0b", "#0c0c0c", "#0d0d0d", "#0e0e0e" };
        JSInterop.Setup<string[]>("harvBranding.getDefaultThemeColors", _ => true).SetResult(defaults);
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var page = Render<Settings>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("form")));
        page.Find("#theme-tab-dark").Click();
        page.Find("button.app-button-secondary").Click();
        page.WaitForAssertion(() => Assert.Equal(_language["SettingsSaved"], page.Find("[role='status']").TextContent));
        Assert.Equal("dark", JSInterop.Invocations.Single(call => call.Identifier == "harvBranding.getDefaultThemeColors").Arguments[0]);
        var fields = new[] { "theme-dark-text", "theme-dark-panel", "theme-dark-accent", "theme-dark-surface", "theme-dark-page" };
        var properties = new[] { "themeDarkText", "themeDarkPanel", "themeDarkAccent", "themeDarkSurface", "themeDarkPage" };
        for (var index = 0; index < fields.Length; index++)
        {
            Assert.Equal(defaults[index], page.Find($"#{fields[index]}").GetAttribute("value"));
            Assert.Equal(defaults[index], _transport.SavedSettings![properties[index]]);
        }
    }

    [Theory]
    [InlineData("en", "More information about Login background image URL", "Optional absolute HTTPS URL; leave empty to use the theme image.")]
    [InlineData("nl", "Meer informatie over URL achtergrondafbeelding aanmelden", "Optionele absolute HTTPS-URL; laat leeg voor de thema-afbeelding.")]
    public async Task ImageUrlHelp_IsAssociatedWithEachFieldAndSupportsInteraction(string language, string label, string hint)
    {
        await _language.SetAsync(language);
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var page = Render<Settings>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("#background-url")));

        foreach (var id in new[] { "favicon-url", "background-url" })
        {
            var help = page.Find($"#{id}-hint");
            Assert.Equal("tooltip", help.GetAttribute("role"));
            Assert.Equal(hint, help.TextContent);
            Assert.Contains($"{id}-hint", page.Find($"#{id}").GetAttribute("aria-describedby"));
            var trigger = page.Find($"button[aria-describedby='{id}-hint']");
            Assert.Equal("button", trigger.GetAttribute("type"));
            Assert.NotNull(trigger.QuerySelector("svg"));
        }
        var backgroundHelp = page.Find("button[aria-describedby='background-url-hint']");
        Assert.Equal(label, backgroundHelp.GetAttribute("aria-label"));
        backgroundHelp.Click();
        Assert.Contains("is-open", page.Find("#background-url-hint").ParentElement!.ClassName);
        backgroundHelp.KeyDown("Escape");
        Assert.Contains("is-dismissed", page.Find("#background-url-hint").ParentElement!.ClassName);
    }

    [Fact]
    public void NonAdmin_CannotLoadSettings()
    {
        _session.SignIn(AdministrationTestTokens.Create("viewer"), 60);
        var page = Render<Settings>();
        Assert.Equal("Access denied", page.Find("h1").TextContent);
        Assert.Equal(0, _transport.Calls);
    }

    [Fact]
    public void InvalidInput_DoesNotSaveAndIsAnnounced()
    {
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var page = Render<Settings>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("form")));
        page.Find("#company-name").Change(" ");
        page.WaitForAssertion(() => Assert.Contains("Enter a company name", page.Find("[role='alert']").TextContent));
        Assert.Equal("true", page.Find("#company-name").GetAttribute("aria-invalid"));
        Assert.Equal("company-name-error", page.Find("#company-name").GetAttribute("aria-describedby"));
        Assert.Null(_transport.SavedName);
    }

    [Fact]
    public void InvalidImageUrls_AreAnnouncedAndNotSaved()
    {
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var page = Render<Settings>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("form")));
        page.Find("#favicon-url").Change("http://example.test/icon.png");
        page.Find("#background-url").Change("https://user@example.test/image.jpg");
        page.WaitForAssertion(() => Assert.Equal("true", page.Find("#background-url").GetAttribute("aria-invalid")));
        Assert.Equal("true", page.Find("#favicon-url").GetAttribute("aria-invalid"));
        Assert.Equal("true", page.Find("#background-url").GetAttribute("aria-invalid"));
        Assert.Contains("favicon-url-hint favicon-error", page.Find("#favicon-url").GetAttribute("aria-describedby"));
        Assert.Contains("background-url-hint background-error", page.Find("#background-url").GetAttribute("aria-describedby"));
        Assert.Equal(2, page.FindAll("form [role='alert']").Count);
        Assert.Null(_transport.SavedName);
    }

    [Fact]
    public void LoadFailure_CanBeRetried()
    {
        _transport.GetStatus = HttpStatusCode.ServiceUnavailable;
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var page = Render<Settings>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("[role='alert']")));
        Assert.Empty(page.FindAll("form"));
        Assert.Contains("app-button-secondary", page.Find("[role='alert'] button").ClassName);
        Assert.Equal("Retry", page.Find("[role='alert'] button").TextContent.Trim());
        _transport.GetStatus = HttpStatusCode.OK;
        page.Find("[role='alert'] button").Click();
        page.WaitForAssertion(() => Assert.Equal("Old name", page.Find("#company-name").GetAttribute("value")));
    }

    [Fact]
    public void SaveFailure_IsAnnouncedAndDoesNotChangeBranding()
    {
        _transport.PutStatus = HttpStatusCode.Forbidden;
        _branding.SetCompanyName("Old name");
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var page = Render<Settings>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("form")));
        page.Find("#company-name").Change("New name");
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("[role='alert']")));
        Assert.Equal("Old name", _branding.CompanyName);
        Assert.Empty(page.FindAll("[role='status']"));
    }

    [Fact]
    public void LosingAdminRole_ClearsSettingsForm()
    {
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var page = Render<Settings>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("form")));
        _session.SignIn(AdministrationTestTokens.Create("viewer"), 60);
        page.WaitForAssertion(() => Assert.Equal("Access denied", page.Find("h1").TextContent));
        Assert.Empty(page.FindAll("form"));
    }

    private sealed class SettingsTransport : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public string? SavedName { get; private set; }
        public Dictionary<string, string>? SavedSettings { get; private set; }
        public HttpStatusCode GetStatus { get; set; } = HttpStatusCode.OK;
        public HttpStatusCode PutStatus { get; set; } = HttpStatusCode.OK;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/api/settings")
                return new HttpResponseMessage(GetStatus) { Content = JsonContent.Create(new { companyName = "Old name", faviconUrl = "", loginBackgroundUrl = "", defaultLanguage = "" }) };
            if (request.Method == HttpMethod.Put && request.RequestUri!.AbsolutePath == "/api/settings")
            {
                if (PutStatus != HttpStatusCode.OK) return new HttpResponseMessage(PutStatus);
                var body = await request.Content!.ReadFromJsonAsync<Dictionary<string, string>>(cancellationToken);
                SavedName = body!["companyName"];
                SavedSettings = body;
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
            }
            if (request.RequestUri!.AbsolutePath == "/api/auth/methods")
            {
                if (request.Method == HttpMethod.Put)
                {
                    var methods = await request.Content!.ReadFromJsonAsync<AuthClient.AuthMethods>(cancellationToken);
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(methods) };
                }
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { loginLink = true, password = true, twoFactor = false }) };
            }
            if (request.RequestUri!.AbsolutePath == "/api/users/me")
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = Guid.NewGuid(), username = "admin", email = "admin@example.test", displayName = "Admin", isActive = true, createdAtUtc = DateTimeOffset.UtcNow, employeeId = (Guid?)null, hasPassword = true, twoFactorEnabled = false }) };
            }
            throw new InvalidOperationException("Unexpected settings request.");
        }
    }
}
