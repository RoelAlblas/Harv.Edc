using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Harv.Edc.Domain.Authorization;
using Harv.Edc.Domain.Users;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Api.Tests;

public sealed class LoginApiTests
{
    [Fact]
    public async Task LoginLink_ExchangesOnceAndAuthenticatesProtectedRequest()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AddUserAsync(factory, "login@example.com");

        var request = await client.PostAsJsonAsync("/api/auth/login-link", new { email = "login@example.com" });

        Assert.Equal(HttpStatusCode.OK, request.StatusCode);
        var message = Assert.Single(factory.Email.Messages);
        Assert.Equal("login@example.com", message.Recipient);
        var link = new Uri(message.Body.Split("\n\n")[1].Trim());
        Assert.Equal("/login", link.AbsolutePath);
        Assert.Contains("#001735", message.HtmlBody);
        Assert.Contains(System.Text.Encodings.Web.HtmlEncoder.Default.Encode(link.AbsoluteUri), message.HtmlBody);
        Assert.Contains("Sign in</a>", message.HtmlBody);
        var token = QueryHelpers.ParseQuery(link.Query)["token"].ToString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            var stored = await db.LoginLinkTokens.SingleAsync();
            Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))), stored.TokenHash);
            Assert.Null(stored.ConsumedAtUtc);
        }

        var exchange = await client.PostAsJsonAsync("/api/auth/token", new { token });
        Assert.Equal(HttpStatusCode.OK, exchange.StatusCode);
        var result = await exchange.Content.ReadFromJsonAsync<TokenResponse>();
        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.Token));
        Assert.True(result.ExpiresInSeconds > 0);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.Token);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/projects")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/token", new { token })).StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LoginLink_NoActiveAccountSendsNotificationWithoutCreatingToken(bool inactiveUserExists)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        const string email = "unknown@example.com";
        if (inactiveUserExists)
        {
            using var setupScope = factory.Services.CreateScope();
            var setupDb = setupScope.ServiceProvider.GetRequiredService<EdcDbContext>();
            var user = new User(email, email, "Inactive User");
            user.Update(email, email, "Inactive User", false);
            setupDb.Users.Add(user);
            await setupDb.SaveChangesAsync();
        }

        var response = await client.PostAsJsonAsync("/api/auth/login-link", new { email });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync());
        var message = Assert.Single(factory.Email.Messages);
        Assert.Equal(email, message.Recipient);
        Assert.Contains("no active Harv EDC account", message.Body);
        Assert.Contains("no active Harv EDC account", message.HtmlBody);
        Assert.Contains("#001735", message.HtmlBody);
        Assert.DoesNotContain("token=", message.Body);
        Assert.DoesNotContain("token=", message.HtmlBody);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
        Assert.Empty(await db.LoginLinkTokens.ToListAsync());
    }

    [Fact]
    public async Task LoginLink_ExpiredTokenCannotBeExchanged()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AddUserAsync(factory, "expired@example.com");
        const string token = "expired-token";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            var user = await db.Users.SingleAsync(user => user.Email == "expired@example.com");
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
            db.LoginLinkTokens.Add(new LoginLinkToken(user.Id, hash, DateTimeOffset.UtcNow.AddMinutes(-1)));
            await db.SaveChangesAsync();
        }

        var response = await client.PostAsJsonAsync("/api/auth/token", new { token });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LoginLink_NewRequestRemovesOutstandingTokens()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AddUserAsync(factory, "single-link@example.com");

        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync("/api/auth/login-link", new { email = "single-link@example.com" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await client.PostAsJsonAsync("/api/auth/login-link", new { email = "single-link@example.com" })).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
        var tokens = await db.LoginLinkTokens.ToListAsync();
        Assert.Single(tokens);
        Assert.Null(tokens[0].ConsumedAtUtc);
    }

    [Fact]
    public async Task LoginLink_IsRateLimitedPerAddress()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();

        for (var attempt = 0; attempt < 10; attempt++)
            Assert.Equal(HttpStatusCode.OK,
                (await client.PostAsJsonAsync("/api/auth/login-link", new { email = $"user{attempt}@example.com" })).StatusCode);

        var response = await client.PostAsJsonAsync("/api/auth/login-link", new { email = "over@example.com" });
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    private static async Task AddUserAsync(ProjectApiFactory factory, string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
        await db.Database.EnsureCreatedAsync();
        var user = new User(email, email, "Login Test");
        var role = new Role("project-viewer", "Project Viewer");
        var permission = new Permission("projects.view", "View projects");
        db.Users.Add(user);
        db.Roles.Add(role);
        db.Permissions.Add(permission);
        db.UserRoles.Add(new UserRole(user.Id, role.Id));
        db.RolePermissions.Add(new RolePermission(role.Id, permission.Id));
        await db.SaveChangesAsync();
    }

    private sealed record TokenResponse(string Token, int ExpiresInSeconds);
}
