using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Harv.Edc.Domain.Users;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Api.Tests;

public sealed class AccountActivationTests
{
    private const string StrongPassword = "Str0ng!Passw0rdX";

    [Fact]
    public async Task CreateUser_SendsOneTimeActivationEmail()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        await EnableAuthMethodsAsync(client, twoFactor: true);
        factory.Email.Clear();

        using var created = await client.PostAsJsonAsync("/api/users",
            new { username = "invitee", email = "invitee@example.test", displayName = "Invitee" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        Assert.True(body.RootElement.GetProperty("activationEmailSent").GetBoolean());

        var message = Assert.Single(factory.Email.Messages);
        Assert.Equal("invitee@example.test", message.Recipient);
        var link = new Uri(message.Body.Split("\n\n")[1].Trim());
        Assert.Equal("/reset-password", link.AbsolutePath);
        var query = QueryHelpers.ParseQuery(link.Query);
        Assert.Equal("setup", query["purpose"].ToString());
        var token = query["token"].ToString();
        Assert.False(string.IsNullOrWhiteSpace(token));

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            var stored = await db.PasswordResetTokens.SingleAsync();
            Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))), stored.TokenHash);
            Assert.True(stored.ExpiresAtUtc > DateTimeOffset.UtcNow.AddDays(6));
        }

        using var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new { token, newPassword = StrongPassword });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        using var resetBody = JsonDocument.Parse(await reset.Content.ReadAsStringAsync());
        var setupToken = resetBody.RootElement.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(setupToken));

        // The issued token authorizes immediate 2FA enrollment with the
        // just-set password — no second sign-in required.
        using var setupRequest = new HttpRequestMessage(HttpMethod.Post, "/api/users/me/two-factor/setup")
        {
            Content = JsonContent.Create(new { password = StrongPassword }),
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", setupToken) }
        };
        using var setup = await client.SendAsync(setupRequest);
        Assert.Equal(HttpStatusCode.OK, setup.StatusCode);

        using var signIn = await client.PostAsJsonAsync("/api/auth/password", new { usernameOrEmail = "invitee", password = StrongPassword });
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/auth/reset-password", new { token, newPassword = StrongPassword })).StatusCode);
    }

    [Fact]
    public async Task ResetPassword_TwoFactorEnrolledAccount_GetsNoSessionToken()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();

        const string token = "enrolled-reset-token";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            await db.Database.EnsureCreatedAsync();
            var hasher = scope.ServiceProvider.GetRequiredService<Harv.Edc.Application.Abstractions.IPasswordHasher>();
            var protector = scope.ServiceProvider.GetRequiredService<Harv.Edc.Application.Abstractions.ISecretProtector>();
            var user = new User("enrolled", "enrolled@example.test", "Enrolled");
            user.SetPassword(hasher.Hash(StrongPassword));
            user.SetTwoFactorSecret(protector.Protect("JBSWY3DPEHPK3PXP"));
            user.EnableTwoFactor();
            db.Users.Add(user);
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
            db.PasswordResetTokens.Add(new PasswordResetToken(user.Id, hash, DateTimeOffset.UtcNow.AddMinutes(15)));
            await db.SaveChangesAsync();
        }

        using var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new { token, newPassword = "N3w!StrongerPass" });

        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        using var body = JsonDocument.Parse(await reset.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Null, body.RootElement.GetProperty("token").ValueKind);
    }

    [Fact]
    public async Task CreateUser_WithoutPasswordMethod_SendsNoActivationEmail()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        factory.Email.Clear();

        using var created = await client.PostAsJsonAsync("/api/users",
            new { username = "linkonly", email = "linkonly@example.test", displayName = "Link Only" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        Assert.False(body.RootElement.GetProperty("activationEmailSent").GetBoolean());
        Assert.Empty(factory.Email.Messages);
    }

    [Fact]
    public async Task LoginLink_UnactivatedAccountGetsActivationInsteadOfSignInToken()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        await EnableAuthMethodsAsync(client);
        var userId = await CreateUserAsync(client, "sealed@example.test");
        factory.Email.Clear();

        var response = await client.PostAsJsonAsync("/api/auth/login-link", new { email = "sealed@example.test" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var message = Assert.Single(factory.Email.Messages);
        Assert.Equal("sealed@example.test", message.Recipient);
        Assert.Contains("purpose=setup", message.Body);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
        Assert.Empty(await db.LoginLinkTokens.Where(token => token.UserId == userId).ToListAsync());
        Assert.Single(await db.PasswordResetTokens.Where(token => token.UserId == userId && token.ConsumedAtUtc == null).ToListAsync());
    }

    [Fact]
    public async Task TokenExchange_UnactivatedAccountIsRejected()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        await EnableAuthMethodsAsync(client);

        const string token = "outstanding-link-token";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            var user = new User("sealed", "sealed2@example.test", "Sealed");
            db.Users.Add(user);
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
            db.LoginLinkTokens.Add(new LoginLinkToken(user.Id, hash, DateTimeOffset.UtcNow.AddMinutes(5)));
            await db.SaveChangesAsync();
        }

        var response = await client.PostAsJsonAsync("/api/auth/token", new { token });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ResendActivation_SendsAgainUntilAccountActivated()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        await EnableAuthMethodsAsync(client);
        var userId = await CreateUserAsync(client, "resend@example.test");
        factory.Email.Clear();

        using var resent = await client.PostAsync($"/api/users/{userId}/activation", null);
        Assert.Equal(HttpStatusCode.NoContent, resent.StatusCode);
        var message = Assert.Single(factory.Email.Messages);
        Assert.Equal("resend@example.test", message.Recipient);
        var link = new Uri(message.Body.Split("\n\n")[1].Trim());
        var token = QueryHelpers.ParseQuery(link.Query)["token"].ToString();

        using var missing = await client.PostAsync($"/api/users/{Guid.NewGuid()}/activation", null);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        using var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new { token, newPassword = StrongPassword });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        using var conflict = await client.PostAsync($"/api/users/{userId}/activation", null);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
    }

    private static async Task EnableAuthMethodsAsync(HttpClient client, bool twoFactor = false)
    {
        using var response = await client.PutAsJsonAsync("/api/settings/auth-methods",
            new { loginLink = true, password = true, twoFactor });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<Guid> CreateUserAsync(HttpClient client, string email)
    {
        using var created = await client.PostAsJsonAsync("/api/users",
            new { username = email.Split('@')[0], email, displayName = "Activation Test" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("id").GetGuid();
    }
}
