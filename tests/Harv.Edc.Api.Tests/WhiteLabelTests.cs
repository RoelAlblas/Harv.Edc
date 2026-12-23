using System.Net;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using Harv.Edc.Clients.Blazor.Branding;
using Harv.Edc.Infrastructure.Email;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;

namespace Harv.Edc.Api.Tests;

public sealed class WhiteLabelTests
{
    [Fact]
    public async Task BrandingEndpoint_ReturnsOnlyPublicSettingsWithoutCaching()
    {
        using var root = new ProjectApiFactory();
        using var factory = root.WithWebHostBuilder(builder => builder.UseSetting("Branding:CompanyName", "Example & Co"));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/branding");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Example & Co", json.RootElement.GetProperty("companyName").GetString());
        Assert.Equal("", json.RootElement.GetProperty("faviconUrl").GetString());
        Assert.Equal("", json.RootElement.GetProperty("loginBackgroundUrl").GetString());
        Assert.Equal("", json.RootElement.GetProperty("defaultLanguage").GetString());
        Assert.Equal("#ffffff", json.RootElement.GetProperty("themeText").GetString());
        Assert.Equal("#001429", json.RootElement.GetProperty("themePanel").GetString());
        Assert.Equal("#ffffff", json.RootElement.GetProperty("themeSurface").GetString());
        Assert.Equal("#050d1a", json.RootElement.GetProperty("themeDarkPanel").GetString());
        Assert.Equal(14, json.RootElement.EnumerateObject().Count());
    }

    [Fact]
    public async Task BrandingEndpoint_UsesDefaultNameWhenNotConfigured()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/branding");
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Harv EDC", json.RootElement.GetProperty("companyName").GetString());
    }

    [Theory]
    [InlineData("Branding:CompanyName", " ")]
    [InlineData("Branding:Email:Background", "red")]
    [InlineData("Branding:Email:LogoUrl", "http://example.test/logo.png")]
    public void InvalidBrandingConfiguration_PreventsStartup(string key, string value)
    {
        using var root = new ProjectApiFactory();
        using var factory = root.WithWebHostBuilder(builder => builder.UseSetting(key, value));
        Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
    }

    [Theory]
    [InlineData("https://company.example/")]
    [InlineData("https://company.example/path")]
    [InlineData("https://company.example/path/..")]
    [InlineData("https://company.example?x=1")]
    [InlineData("https://user@company.example")]
    [InlineData("*")]
    public void InvalidCorsOrigin_PreventsStartup(string origin)
    {
        using var root = new ProjectApiFactory();
        using var factory = root.WithWebHostBuilder(builder => builder.UseSetting("Cors:AllowedOrigins:0", origin));
        Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
    }

    [Theory]
    [InlineData("https://company.example", true)]
    [InlineData("https://other.example", false)]
    public async Task BrandingEndpoint_AllowsOnlyConfiguredOrigins(string origin, bool allowed)
    {
        using var root = new ProjectApiFactory();
        using var factory = root.WithWebHostBuilder(builder => builder.UseSetting("Cors:AllowedOrigins:0", "https://company.example"));
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/branding");
        request.Headers.Add("Origin", origin);

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
        if (allowed)
            Assert.Equal(origin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task Cors_NormalizesDefaultPortAndHostCasing()
    {
        using var root = new ProjectApiFactory();
        using var factory = root.WithWebHostBuilder(builder => builder.UseSetting("Cors:AllowedOrigins:0", "https://COMPANY.example:443"));
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/branding");
        request.Headers.Add("Origin", "https://company.example");
        using var response = await client.SendAsync(request);
        Assert.Equal("https://company.example", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task Cors_AllowsConfiguredPreflight()
    {
        using var root = new ProjectApiFactory();
        using var factory = root.WithWebHostBuilder(builder => builder.UseSetting("Cors:AllowedOrigins:0", "https://company.example"));
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login-link");
        request.Headers.Add("Origin", "https://company.example");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        using var response = await client.SendAsync(request);
        Assert.Equal("https://company.example", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Contains("POST", response.Headers.GetValues("Access-Control-Allow-Methods"));
    }

    [Fact]
    public async Task Cors_DoesNotAllowUnconfiguredOrigin()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/branding");
        request.Headers.Add("Origin", "https://company.example");
        using var response = await client.SendAsync(request);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task SiteBranding_LoadsNameAndCanRetryAfterFailure()
    {
        var attempts = 0;
        using var http = new HttpClient(new StubHandler(_ => ++attempts == 1
            ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { companyName = "Example Co" }) }))
        { BaseAddress = new Uri("https://api.example/") };
        var branding = new SiteBranding(http);

        await Assert.ThrowsAsync<HttpRequestException>(() => branding.LoadAsync());
        Assert.Null(branding.CompanyName);
        await branding.LoadAsync();
        Assert.Equal("Example Co", branding.CompanyName);
    }

    [Fact]
    public async Task SiteBranding_RejectsInvalidResponse()
    {
        using var http = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        { Content = JsonContent.Create(new { companyName = " " }) })) { BaseAddress = new Uri("https://api.example/") };
        var branding = new SiteBranding(http);

        await Assert.ThrowsAsync<InvalidOperationException>(() => branding.LoadAsync());
        Assert.Null(branding.CompanyName);
    }

    [Fact]
    public void EmailTheme_AppliesColorsAndEncodesLogoUrl()
    {
        var theme = new EmailThemeOptions
        {
            Background = "#123456", ButtonBackground = "#654321", Accent = "#abcdef",
            LogoUrl = "https://example.test/logo.png?a=1&b=2"
        };
        var signIn = LoginEmailTemplate.SignIn(new Uri("https://example.test/login?token=test"), "Example", theme);
        var noAccount = LoginEmailTemplate.NoAccount("Example", theme);

        Assert.Contains("background-color:#123456", signIn);
        Assert.Contains("background-color:#654321", signIn);
        Assert.Contains("color:#abcdef", noAccount);
        Assert.Contains(HtmlEncoder.Default.Encode(theme.LogoUrl), signIn);
        Assert.Contains("alt=\"\"", noAccount);
        Assert.Contains("Example", noAccount);
    }

    [Theory]
    [InlineData("red", null)]
    [InlineData("#123456; color:red", null)]
    [InlineData("#123456", "http://example.test/logo.png")]
    [InlineData("#123456", "javascript:alert(1)")]
    public void EmailTheme_RejectsUnsafeValues(string background, string? logoUrl)
    {
        var theme = new EmailThemeOptions { Background = background, LogoUrl = logoUrl };
        Assert.Throws<ArgumentException>(() => LoginEmailTemplate.NoAccount("Company", theme));
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
