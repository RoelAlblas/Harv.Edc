using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Harv.Edc.Clients.Blazor.Authentication;
using Microsoft.IdentityModel.Tokens;

namespace Harv.Edc.Api.Tests;

public sealed class LoginSessionTests
{
    [Theory]
    [InlineData("none", false)]
    [InlineData("single", true)]
    [InlineData("multiple", true)]
    [InlineData("viewer", false)]
    public void SignIn_ReadsActualIssuerRoleClaims(string roles, bool isAdmin)
    {
        var token = roles switch
        {
            "none" => AdministrationTestTokens.Create(),
            "single" => AdministrationTestTokens.Create("AdMiN"),
            "multiple" => AdministrationTestTokens.Create("viewer", "ADMIN"),
            _ => AdministrationTestTokens.Create("viewer")
        };
        using var payload = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(token.Split('.')[1]));
        var hasRole = payload.RootElement.TryGetProperty(ClaimTypes.Role, out var role);
        Assert.Equal(roles != "none", hasRole);
        if (hasRole) Assert.Equal(roles == "multiple" ? JsonValueKind.Array : JsonValueKind.String, role.ValueKind);

        using var session = new LoginSession();
        session.SignIn(token, 60);
        Assert.True(session.IsAuthenticated);
        Assert.Equal(isAdmin, session.IsAdministrator);
        Assert.Equal(token, session.Token);
    }

    [Theory]
    [InlineData("not-a-jwt")]
    [InlineData("e30.e30.")]
    [InlineData("e30.@@@.c2ln")]
    public void SignIn_InvalidTokenClearsPreviousSession(string token)
    {
        using var session = new LoginSession();
        session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        Assert.Throws<InvalidOperationException>(() => session.SignIn(token, 60));
        Assert.False(session.IsAuthenticated);
        Assert.False(session.IsAdministrator);
        Assert.Null(session.Token);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("42")]
    [InlineData("[\"admin\",42]")]
    [InlineData("[\"admin\",null]")]
    public void SignIn_RejectsInvalidRoleShapes(string role)
    {
        using var session = new LoginSession();
        var payload = "{\"" + ClaimTypes.Role + "\":" + role + "}";
        Assert.Throws<InvalidOperationException>(() => session.SignIn(AdministrationTestTokens.WithPayload(payload), 60));
        Assert.False(session.IsAdministrator);
    }

    [Fact]
    public void SignIn_OnlyUsesIssuerRoleClaim()
    {
        using var session = new LoginSession();
        session.SignIn(AdministrationTestTokens.WithPayload("{\"role\":\"admin\"}"), 60);
        Assert.True(session.IsAuthenticated);
        Assert.False(session.IsAdministrator);
    }

    [Fact]
    public void ReplacementAndSignOut_UpdateRoleAndNotify()
    {
        using var session = new LoginSession();
        var changes = 0;
        session.Changed += () => changes++;
        session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        session.SignIn(AdministrationTestTokens.Create("viewer"), 60);
        Assert.True(session.IsAuthenticated);
        Assert.False(session.IsAdministrator);
        session.SignOut();
        Assert.False(session.IsAuthenticated);
        Assert.Null(session.Token);
        Assert.Equal(3, changes);
    }

    [Fact]
    public async Task Expiration_ClearsRolesAndNotifiesWhileIdle()
    {
        using var session = new LoginSession();
        var expired = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        session.Changed += () => { if (!session.IsAuthenticated) expired.TrySetResult(); };
        session.SignIn(AdministrationTestTokens.Create("admin"), 1);
        await expired.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.False(session.IsAdministrator);
        Assert.Null(session.Token);
    }
}
