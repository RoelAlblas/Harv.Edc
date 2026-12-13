using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Api.Tests;

public sealed class SettingsApiTests
{
    [Fact]
    public async Task Admin_CanPersistCompanyName_UsedByBrandingAndEmail()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));

        using var update = await client.PutAsJsonAsync("/api/settings/company-name", new { companyName = "  Example & Partners  " });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        using var saved = JsonDocument.Parse(await update.Content.ReadAsStringAsync());
        Assert.Equal("Example & Partners", saved.RootElement.GetProperty("companyName").GetString());
        using var settings = await client.GetAsync("/api/settings");
        Assert.Equal(HttpStatusCode.OK, settings.StatusCode);
        Assert.True(settings.Headers.CacheControl?.NoStore);
        using var settingsBody = JsonDocument.Parse(await settings.Content.ReadAsStringAsync());
        Assert.Equal("Example & Partners", settingsBody.RootElement.GetProperty("companyName").GetString());
        using var branding = await client.GetAsync("/api/branding");
        using var brandingBody = JsonDocument.Parse(await branding.Content.ReadAsStringAsync());
        Assert.Equal("Example & Partners", brandingBody.RootElement.GetProperty("companyName").GetString());
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            var row = await db.Set<Setting>().SingleAsync();
            Assert.Equal("CompanyName", row.Key);
            Assert.Equal("Example & Partners", row.Value);
        }
        factory.Email.Clear();
        using var login = await client.PostAsJsonAsync("/api/auth/login-link", new { email = "test@example.com" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var email = Assert.Single(factory.Email.Messages);
        Assert.Contains("Example & Partners", email.Subject);
        Assert.Contains("Example & Partners", email.Body);
        Assert.Contains("Example &amp; Partners", email.HtmlBody);
    }

    [Fact]
    public async Task UpdatingCompanyName_PreservesOtherSettingsAndReplacesExistingValue()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            db.Set<Setting>().Add(new Setting { Key = "OtherSetting", Value = "unchanged" });
            await db.SaveChangesAsync();
        }
        using var first = await client.PutAsJsonAsync("/api/settings/company-name", new { companyName = "First" });
        using var second = await client.PutAsJsonAsync("/api/settings/company-name", new { companyName = "Second" });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        using var scopeAfter = factory.Services.CreateScope();
        var rows = await scopeAfter.ServiceProvider.GetRequiredService<EdcDbContext>().Set<Setting>().ToDictionaryAsync(x => x.Key, x => x.Value);
        Assert.Equal(2, rows.Count);
        Assert.Equal("Second", rows["CompanyName"]);
        Assert.Equal("unchanged", rows["OtherSetting"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("name\nnext")]
    public async Task InvalidName_IsRejectedAndDoesNotPersist(string name)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        using var response = await client.PutAsJsonAsync("/api/settings/company-name", new { companyName = name });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<EdcDbContext>().Set<Setting>().ToListAsync());
    }

    [Fact]
    public async Task SiteSettings_PersistAndArePubliclyAvailable()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        var values = new { companyName = "Example", faviconUrl = "https://example.test/icon.png", loginBackgroundUrl = "https://example.test/background.jpg", defaultLanguage = "nl" };
        using var update = await client.PutAsJsonAsync("/api/settings", values);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        using var settings = await client.GetAsync("/api/settings");
        client.DefaultRequestHeaders.Authorization = null;
        using var branding = await client.GetAsync("/api/branding");
        Assert.True(branding.Headers.CacheControl?.NoStore);
        foreach (var response in new[] { settings, branding })
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal("Example", json.RootElement.GetProperty("companyName").GetString());
            Assert.Equal(values.faviconUrl, json.RootElement.GetProperty("faviconUrl").GetString());
            Assert.Equal(values.loginBackgroundUrl, json.RootElement.GetProperty("loginBackgroundUrl").GetString());
            Assert.Equal("nl", json.RootElement.GetProperty("defaultLanguage").GetString());
        }
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        using var reset = await client.PutAsJsonAsync("/api/settings", new { companyName = "Example", faviconUrl = "", loginBackgroundUrl = "", defaultLanguage = "" });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        using var scope = factory.Services.CreateScope();
        var rows = await scope.ServiceProvider.GetRequiredService<EdcDbContext>().Set<Setting>().ToDictionaryAsync(setting => setting.Key, setting => setting.Value);
        Assert.Equal(16, rows.Count);
        Assert.Equal("", rows["FaviconUrl"]);
        Assert.Equal("", rows["LoginBackgroundUrl"]);
        Assert.Equal("", rows["DefaultLanguage"]);
    }

    [Theory]
    [InlineData("rgba(0, 20, 45, 0.82)", true)]
    [InlineData("rgb(10, 20, 30)", true)]
    [InlineData("rgba(0,0,0,2)", false)]
    [InlineData("rgba(0);color:red;/*)", false)]
    public async Task ThemeColors_ValidateForWebsiteAndEmail(string color, bool valid)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        using var update = await client.PutAsJsonAsync("/api/settings", new { companyName = "Example", themePanel = color });
        Assert.Equal(valid ? HttpStatusCode.OK : HttpStatusCode.BadRequest, update.StatusCode);
        if (!valid) return;

        factory.Email.Clear();
        using var response = await client.PostAsJsonAsync("/api/auth/login-link", new { email = "unknown@example.com" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($"background-color:{color}", Assert.Single(factory.Email.Messages).HtmlBody);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SavedTheme_IsPublicAndUsedByLoginEmails(bool knownUser)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        var values = new
        {
            companyName = "Example", faviconUrl = "", loginBackgroundUrl = "", defaultLanguage = "en",
            themeText = "#112233", themePanel = "#223344", themeCompanyName = "#334455",
            themeInputBorder = "#445566", themeInputBackground = "#ffffff", themeInputText = "#111111",
            themeAccent = "#556677", themeButtonBackground = "#667788", themeButtonText = "#778899",
            themeFocus = "#889900", themeLoadingTrack = "#990011", themeSelectionBackground = "#aabbcc",
            themeEmailBackground = "#123456"
        };
        using var update = await client.PutAsJsonAsync("/api/settings", values);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        client.DefaultRequestHeaders.Authorization = null;
        using var branding = await client.GetAsync("/api/branding");
        using var json = JsonDocument.Parse(await branding.Content.ReadAsStringAsync());
        Assert.Equal(values.themeText, json.RootElement.GetProperty("themeText").GetString());
        Assert.Equal(values.themeSelectionBackground, json.RootElement.GetProperty("themeSelectionBackground").GetString());
        Assert.Equal(values.themeEmailBackground, json.RootElement.GetProperty("themeEmailBackground").GetString());

        factory.Email.Clear();
        using var response = await client.PostAsJsonAsync("/api/auth/login-link", new { email = knownUser ? "test@example.com" : "unknown@example.com" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = Assert.Single(factory.Email.Messages).HtmlBody;
        Assert.Contains("<body style=\"margin:0;padding:0;background-color:#123456;", html);
        Assert.Contains("style=\"background-color:#123456;\"", html);
        Assert.Contains("background-color:#223344", html);
        Assert.Contains("border:1px solid #445566", html);
        Assert.Contains("color:#112233", html);
        Assert.Contains("color:#334455", html);
        if (knownUser)
        {
            Assert.Contains("background-color:#667788", html);
            Assert.Contains("border:1px solid #556677", html);
            Assert.Contains("color:#778899", html);
            Assert.Contains("style=\"color:#556677;\"", html);
        }

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        using var secondUpdate = await client.PutAsJsonAsync("/api/settings", values with { themePanel = "#abcdef", themeEmailBackground = "#fedcba" });
        Assert.Equal(HttpStatusCode.OK, secondUpdate.StatusCode);
        factory.Email.Clear();
        using var secondResponse = await client.PostAsJsonAsync("/api/auth/login-link", new { email = knownUser ? "test@example.com" : "unknown@example.com" });
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        var updatedHtml = Assert.Single(factory.Email.Messages).HtmlBody;
        Assert.Contains("background-color:#abcdef", updatedHtml);
        Assert.Contains("<body style=\"margin:0;padding:0;background-color:#fedcba;", updatedHtml);
    }

    [Fact]
    public async Task EmailBackground_InvalidValueIsRejectedAndOlderUpdatesPreserveSavedColor()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        using var saved = await client.PutAsJsonAsync("/api/settings", new { companyName = "Example", themeEmailBackground = "#123456" });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        using var invalid = await client.PutAsJsonAsync("/api/settings", new { companyName = "Example", themeEmailBackground = "red; color:blue" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        using var legacy = await client.PutAsJsonAsync("/api/settings", new { companyName = "Example" });
        Assert.Equal(HttpStatusCode.OK, legacy.StatusCode);
        using var branding = await client.GetAsync("/api/branding");
        using var json = JsonDocument.Parse(await branding.Content.ReadAsStringAsync());
        Assert.Equal("#123456", json.RootElement.GetProperty("themeEmailBackground").GetString());
    }

    [Theory]
    [InlineData("http://example.test/icon.png", "", "nl")]
    [InlineData("https://user:password@example.test/icon.png", "", "nl")]
    [InlineData("", "javascript:alert(1)", "nl")]
    [InlineData("", "", "fr")]
    public async Task InvalidSiteSettings_AreRejectedWithoutPartialWrites(string faviconUrl, string loginBackgroundUrl, string defaultLanguage)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        using var response = await client.PutAsJsonAsync("/api/settings", new { companyName = "Example", faviconUrl, loginBackgroundUrl, defaultLanguage });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var scope = factory.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<EdcDbContext>().Set<Setting>().ToListAsync());
    }

    [Fact]
    public async Task Settings_RejectAnonymousAndNonAdminReadsAndWrites()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        using var anonymous = await client.GetAsync("/api/settings");
        using var anonymousWrite = await client.PutAsJsonAsync("/api/settings/company-name", new { companyName = "Not allowed" });
        using var anonymousSiteWrite = await client.PutAsJsonAsync("/api/settings", new { companyName = "Not allowed", faviconUrl = "", loginBackgroundUrl = "", defaultLanguage = "" });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousWrite.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousSiteWrite.StatusCode);
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        var token = await issuer.CreateTokenAsync(Guid.NewGuid(), "viewer", "viewer@example.test", [], Array.Empty<string>(), CancellationToken.None);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        using var forbidden = await client.GetAsync("/api/settings");
        using var forbiddenWrite = await client.PutAsJsonAsync("/api/settings/company-name", new { companyName = "Not allowed" });
        using var forbiddenSiteWrite = await client.PutAsJsonAsync("/api/settings", new { companyName = "Not allowed", faviconUrl = "", loginBackgroundUrl = "", defaultLanguage = "" });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenWrite.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenSiteWrite.StatusCode);
    }
}
