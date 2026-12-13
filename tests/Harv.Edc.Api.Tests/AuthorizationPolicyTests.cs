using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Users;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Harv.Edc.Api.Tests;

public sealed class AuthorizationPolicyTests
{
    [Theory]
    [InlineData("/api/users")]
    [InlineData("/api/roles")]
    [InlineData("/api/permissions")]
    [InlineData("/api/role-permissions")]
    [InlineData("/api/user-roles")]
    public async Task Administration_RequiresAdminForReadsAndWrites(string path)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        using var anonymousRead = await client.GetAsync(path);
        using var anonymousWrite = await client.PostAsJsonAsync(path, new { });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousRead.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousWrite.StatusCode);

        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        var user = await issuer.CreateTokenAsync(Guid.NewGuid(), "user", "user@example.test", ["viewer"], Array.Empty<string>(), CancellationToken.None);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user.Token);
        using var forbiddenRead = await client.GetAsync(path);
        using var forbiddenWrite = await client.PostAsJsonAsync(path, new { });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRead.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenWrite.StatusCode);

        var admin = await issuer.CreateTokenAsync(Guid.NewGuid(), "admin", "admin@example.test", ["AdMiN"], Array.Empty<string>(), CancellationToken.None);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.Token);
        using var allowed = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [Fact]
    public async Task SelfService_ReturnsOnlyTokenSubjectAndDoesNotGrantAdministration()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        using var anonymous = await client.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var first = new User("first", "first@example.test", "First User");
        var second = new User("second", "second@example.test", "Second User");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            db.Users.AddRange(first, second);
            await db.SaveChangesAsync();
        }

        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        foreach (var user in new[] { first, second })
        {
            var token = await issuer.CreateTokenAsync(user.Id, user.Username, user.Email, [], Array.Empty<string>(), CancellationToken.None);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
            using var response = await client.GetAsync("/api/users/me");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(user.Id, body.RootElement.GetProperty("id").GetGuid());
            Assert.Equal(user.Email, body.RootElement.GetProperty("email").GetString());
        }

        using var otherUser = await client.GetAsync($"/api/users/{first.Id}");
        using var ownAdminRecord = await client.GetAsync($"/api/users/{second.Id}");
        using var update = await client.PutAsJsonAsync($"/api/users/{second.Id}", new { username = "second", email = "second@example.test", displayName = "Changed", isActive = true });
        using var updateMe = await client.PutAsJsonAsync("/api/users/me", new { displayName = "Changed" });
        Assert.Equal(HttpStatusCode.Forbidden, otherUser.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, ownAdminRecord.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, updateMe.StatusCode);

        var admin = await issuer.CreateTokenAsync(first.Id, first.Username, first.Email, ["admin"], Array.Empty<string>(), CancellationToken.None);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.Token);
        using var adminProfile = await client.GetAsync($"/api/users/me?id={second.Id}");
        Assert.Equal(HttpStatusCode.OK, adminProfile.StatusCode);
        using var adminBody = JsonDocument.Parse(await adminProfile.Content.ReadAsStringAsync());
        Assert.Equal(first.Id, adminBody.RootElement.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task SelfService_MissingAccountReturnsNotFound()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        var token = await issuer.CreateTokenAsync(Guid.NewGuid(), "missing", "missing@example.test", [], Array.Empty<string>(), CancellationToken.None);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        using var response = await client.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("invalid")]
    [InlineData("empty")]
    [InlineData("multiple")]
    public async Task SelfService_RejectsInvalidSubjects(string kind)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var configuration = factory.Services.GetRequiredService<IConfiguration>();
        var claims = kind switch
        {
            "missing" => Array.Empty<Claim>(),
            "invalid" => [new Claim(JwtRegisteredClaimNames.Sub, "not-a-guid")],
            "empty" => [new Claim(JwtRegisteredClaimNames.Sub, Guid.Empty.ToString())],
            _ => new[] { new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()), new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()) },
        };
        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!)), SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        using var response = await client.GetAsync("/api/users/me");
        Assert.Equal(kind == "multiple" ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public void SelfService_RejectsMultipleNameIdentifiers()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
        ], "test"));

        Assert.False(AuthorizationPolicies.TryGetUserId(principal, out _));
    }
}
