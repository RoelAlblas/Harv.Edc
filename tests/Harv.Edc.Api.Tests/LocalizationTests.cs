using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Harv.Edc.Application.Settings;
using Harv.Edc.Domain.Users;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Api.Tests;

public sealed class LocalizationTests
{
    [Theory]
    [InlineData("nl", "E-mailadres is verplicht.")]
    [InlineData("en", "The Email field is required.")]
    [InlineData("fr", "The Email field is required.")]
    public async Task LoginValidation_UsesRequestedOrDefaultLanguage(string language, string expected)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(language);

        using var response = await client.PostAsJsonAsync("/api/auth/login-link", new { email = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(language == "nl" ? "nl" : "en", Assert.Single(response.Content.Headers.ContentLanguage));
        Assert.Contains("Accept-Language", response.Headers.Vary);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains(expected, body);
    }

    [Fact]
    public async Task ProjectValidation_UsesDutchMessages()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var jwt = await factory.GetJwtAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("nl");

        using var response = await client.PostAsJsonAsync("/api/projects", new { projectNumber = "", name = "", description = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Projectnummer is verplicht.", body);
        Assert.Contains("Naam is verplicht.", body);
        Assert.Contains("Beschrijving is verplicht.", body);
        using var document = JsonDocument.Parse(body);
        Assert.Equal("Er zijn een of meer validatiefouten opgetreden.", document.RootElement.GetProperty("title").GetString());
    }

    [Theory]
    [InlineData("nl", "Token is verplicht.")]
    [InlineData("en", "Token is required.")]
    public async Task TokenValidation_UsesRequestedLanguage(string language, string expected)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(language);

        using var response = await client.PostAsJsonAsync("/api/auth/token", new { token = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(expected, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ResultError_LocalizesDetailAndPreservesCode()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var jwt = await factory.GetJwtAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("nl");

        using var response = await client.GetAsync($"/api/projects/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("not_found", document.RootElement.GetProperty("code").GetString());
        Assert.Equal("Niet gevonden.", document.RootElement.GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LoginEmail_UsesRequestedLanguageForBothMessageFormats(bool knownUser)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("nl-NL,nl;q=0.9,en;q=0.8");
        if (knownUser)
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            db.Users.Add(new User("dutch", "dutch@example.com", "Dutch"));
            await db.SaveChangesAsync();
        }

        using var response = await client.PostAsJsonAsync("/api/auth/login-link", new { email = "dutch@example.com" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var message = Assert.Single(factory.Email.Messages);
        Assert.Contains(knownUser ? "aanmeldlink" : "aanmeldverzoek", message.Subject);
        Assert.Contains(knownUser ? "eenmalige link" : "geen actief", message.Body);
        Assert.Contains(knownUser ? "eenmalige link" : "geen actief", message.HtmlBody);
        Assert.Contains("<html lang=\"nl\">", message.HtmlBody);
    }

    [Theory]
    [InlineData("nl-NL", "nl")]
    [InlineData("en", "en")]
    [InlineData("fr", "en")]
    public async Task LoginEmail_LinkCarriesNegotiatedLanguageAndPreservesExistingQuery(string requested, string expected)
    {
        using var root = new ProjectApiFactory();
        using var factory = root.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Email:LoginUrl"] = "https://example.test/login?source=email" })));
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(requested);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            db.Users.Add(new User("link", "link@example.com", "Link"));
            await db.SaveChangesAsync();
        }

        using var response = await client.PostAsJsonAsync("/api/auth/login-link", new { email = "link@example.com" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var message = Assert.Single(root.Email.Messages);
        var link = new Uri(message.Body.Split("\n\n")[1].Trim());
        var query = QueryHelpers.ParseQuery(link.Query);
        Assert.Equal("email", query["source"].ToString());
        Assert.Equal(expected, query["language"].ToString());
        Assert.False(string.IsNullOrWhiteSpace(query["token"].ToString()));
        Assert.Contains(System.Text.Encodings.Web.HtmlEncoder.Default.Encode(link.AbsoluteUri), message.HtmlBody);
        using var tokenResponse = await client.PostAsJsonAsync("/api/auth/token", new { token = query["token"].ToString() });
        Assert.Equal(HttpStatusCode.OK, tokenResponse.StatusCode);
    }

    [Theory]
    [InlineData("nl", null, "nl")]
    [InlineData("en", null, "en")]
    [InlineData("", null, "en")]
    [InlineData("nl", "en", "en")]
    [InlineData("en", "nl", "nl")]
    [InlineData("nl", "fr", "en")]
    public async Task LoginEmail_WithoutAcceptLanguageUsesStoredDefaultLanguage(string storedDefault, string? acceptLanguage, string expected)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        if (acceptLanguage is not null)
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd(acceptLanguage);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            db.Add(new Setting { Key = SettingKeys.DefaultLanguage, Value = storedDefault });
            await db.SaveChangesAsync();
        }

        using var response = await client.PostAsJsonAsync("/api/auth/login-link", new { email = "nobody@example.com" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var message = Assert.Single(factory.Email.Messages);
        Assert.Contains($"<html lang=\"{expected}\">", message.HtmlBody);
        Assert.Contains(expected == "nl" ? "aanmeldverzoek" : "sign-in request", message.Subject);
    }
}
