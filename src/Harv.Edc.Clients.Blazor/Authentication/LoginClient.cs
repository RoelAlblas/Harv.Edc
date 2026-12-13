using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Harv.Edc.Clients.Blazor.Authentication;

public sealed class LoginClient(HttpClient http, LoginSession session, ILogger<LoginClient>? logger = null)
{
    public async Task<bool> ExchangeAsync(string token, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync("api/auth/token", new { token }, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return false;

        response.EnsureSuccessStatusCode();
        TokenResponse? result;
        try
        {
            result = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
        }
        catch (JsonException)
        {
            session.SignOut();
            logger?.LogWarning("The sign-in service returned an invalid response.");
            throw new InvalidOperationException("The sign-in service returned an invalid response.");
        }

        if (result is null || string.IsNullOrWhiteSpace(result.Token) || result.ExpiresInSeconds <= 0)
        {
            session.SignOut();
            logger?.LogWarning("The sign-in service returned an invalid response.");
            throw new InvalidOperationException("The sign-in service returned an invalid response.");
        }

        try { session.SignIn(result.Token, result.ExpiresInSeconds); }
        catch (InvalidOperationException)
        {
            logger?.LogWarning("The sign-in service returned an invalid token.");
            throw;
        }
        return true;
    }

    private sealed record TokenResponse(string? Token, int ExpiresInSeconds);
}
