using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Harv.Edc.Api.Tests;

public sealed class RefreshTokenTests
{
    [Fact]
    public async Task Refresh_WithoutCookie_ReturnsUnauthorized()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/auth/refresh", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LoginAndRefresh_RotatesCookieAndIssuesAccessToken()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var (_, cookie) = await SignInAndCaptureCookieAsync(factory, client);
        Assert.NotNull(cookie);

        using var response = await SendRefreshAsync(client, cookie);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var token = body.RootElement.GetProperty("token").GetString();
        Assert.False(string.IsNullOrEmpty(token));
        Assert.True(body.RootElement.GetProperty("expiresInSeconds").GetInt32() > 0);

        var rotated = RefreshCookieValue(response);
        Assert.NotNull(rotated);
        Assert.NotEqual(cookie, rotated);
    }

    [Fact]
    public async Task Refresh_RejectsReusedRotatedToken_AndRevokesFamily()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var (_, firstCookie) = await SignInAndCaptureCookieAsync(factory, client);
        Assert.NotNull(firstCookie);

        using var rotated = await SendRefreshAsync(client, firstCookie);
        rotated.EnsureSuccessStatusCode();
        var rotatedCookie = RefreshCookieValue(rotated);
        Assert.NotNull(rotatedCookie);
        Assert.NotEqual(firstCookie, rotatedCookie);

        // Reuse of the rotated-out cookie: rejected and revokes the whole family.
        using var replay = await SendRefreshAsync(client, firstCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        // The rotated cookie is dead too (reuse detection).
        using var dead = await SendRefreshAsync(client, rotatedCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, dead.StatusCode);
    }

    [Fact]
    public async Task Logout_RevokesAndClearsRefreshCookie()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var (jwt, cookie) = await SignInAndCaptureCookieAsync(factory, client);
        Assert.NotNull(cookie);

        using var logout = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout") { Content = JsonContent.Create(new { }) };
        logout.Headers.Add("Cookie", $"edc_refresh={cookie}");
        logout.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        using var response = await client.SendAsync(logout);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var after = await SendRefreshAsync(client, cookie);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    private static async Task<(string Jwt, string? Cookie)> SignInAndCaptureCookieAsync(ProjectApiFactory factory, HttpClient client)
    {
        await factory.GetJwtAsync(client); // seeds the user and permissions
        factory.Email.Clear();
        using var request = await client.PostAsJsonAsync("/api/auth/login-link", new { email = "test@example.com" });
        request.EnsureSuccessStatusCode();
        var email = Assert.Single(factory.Email.Messages);
        var loginUri = new Uri(email.Body.Split("\n\n")[1].Trim());
        var loginToken = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(loginUri.Query)["token"].ToString();

        var exchange = await client.PostAsJsonAsync("/api/auth/token", new { token = loginToken });
        exchange.EnsureSuccessStatusCode();
        var jwt = (await exchange.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
        return (jwt, RefreshCookieValue(exchange));
    }

    private static Task<HttpResponseMessage> SendRefreshAsync(HttpClient client, string? cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh") { Content = JsonContent.Create(new { }) };
        if (cookie is not null)
            request.Headers.Add("Cookie", $"edc_refresh={cookie}");
        return client.SendAsync(request);
    }

    private static string? RefreshCookieValue(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.Select(value => value.Split(';')[0])
                .Where(pair => pair.StartsWith("edc_refresh=", StringComparison.Ordinal))
                .Select(pair => pair["edc_refresh=".Length..])
                .FirstOrDefault()
            : null;
}
