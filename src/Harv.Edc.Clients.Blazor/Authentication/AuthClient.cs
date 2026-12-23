using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.JSInterop;

namespace Harv.Edc.Clients.Blazor.Authentication;

public sealed class AuthClient(HttpClient http, LoginSession session)
{
    public async Task<AuthMethods> GetMethodsAsync(CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync("api/auth/methods", cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<AuthMethods>(cancellationToken);
        return result ?? new AuthMethods(true, false, false);
    }

    public async Task<PasswordSignInOutcome> SignInWithPasswordAsync(string usernameOrEmail, string password, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync("api/auth/password", new { usernameOrEmail, password }, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return PasswordSignInOutcome.Failed;
        if (!response.IsSuccessStatusCode)
            return PasswordSignInOutcome.Error;

        var result = await response.Content.ReadFromJsonAsync<PasswordSignInResponse>(cancellationToken);
        if (result is null)
            return PasswordSignInOutcome.Error;
        if (result.RequiresTwoFactor && result.ChallengeId is { } challengeId)
            return new PasswordSignInOutcome(PasswordSignInStatus.RequiresTwoFactor, challengeId);
        if (!result.RequiresTwoFactor && !string.IsNullOrWhiteSpace(result.Token) && result.ExpiresInSeconds > 0)
        {
            session.SignIn(result.Token, result.ExpiresInSeconds);
            return new PasswordSignInOutcome(PasswordSignInStatus.Success, null);
        }
        return PasswordSignInOutcome.Error;
    }

    public async Task<bool> CompleteTwoFactorAsync(Guid challengeId, string code, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync("api/auth/two-factor", new { challengeId, code }, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return false;
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
        if (result is null || string.IsNullOrWhiteSpace(result.Token) || result.ExpiresInSeconds <= 0)
            throw new InvalidOperationException("The sign-in service returned an invalid response.");
        session.SignIn(result.Token, result.ExpiresInSeconds);
        return true;
    }

    public async Task<bool> RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync("api/auth/forgot-password", new { email }, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    public async Task<ResetPasswordOutcome> ResetPasswordAsync(string token, string newPassword, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync("api/auth/reset-password", new { token, newPassword }, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return new ResetPasswordOutcome(ResetPasswordStatus.InvalidToken, null, 0);
        if (!response.IsSuccessStatusCode)
            return new ResetPasswordOutcome(ResetPasswordStatus.Error, null, 0);

        var result = await response.Content.ReadFromJsonAsync<ResetPasswordResponse>(cancellationToken);
        if (result is null)
            return new ResetPasswordOutcome(ResetPasswordStatus.Error, null, 0);
        return new ResetPasswordOutcome(ResetPasswordStatus.Success, result.Token, result.ExpiresInSeconds);
    }

    public async Task<bool> ChangePasswordAsync(string? currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync("api/users/me/password", new { currentPassword, newPassword }, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return false;
        response.EnsureSuccessStatusCode();
        return true;
    }

    public async Task<AuthMethods> UpdateMethodsAsync(AuthMethods methods, CancellationToken cancellationToken = default)
    {
        using var response = await http.PutAsJsonAsync("api/settings/auth-methods", methods, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthMethods>(cancellationToken)) ?? methods;
    }

    public async Task<TwoFactorSetup?> BeginTwoFactorSetupAsync(string password, string? bearerToken = null, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/users/me/two-factor/setup")
        {
            Content = JsonContent.Create(new { password })
        };
        if (bearerToken is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return null;
        return await response.Content.ReadFromJsonAsync<TwoFactorSetup>(cancellationToken);
    }

    public async Task<IReadOnlyList<string>?> ConfirmTwoFactorSetupAsync(string code, string? bearerToken = null, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/users/me/two-factor/confirm")
        {
            Content = JsonContent.Create(new { code })
        };
        if (bearerToken is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        using var response = await http.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return null;
        var result = await response.Content.ReadFromJsonAsync<TwoFactorConfirmResponse>(cancellationToken);
        return result?.RecoveryCodes;
    }

    public async Task<bool> DisableTwoFactorAsync(string code, string password, CancellationToken cancellationToken = default)
    {
        using var response = await http.SendAsync(
            new HttpRequestMessage(HttpMethod.Delete, "api/users/me/two-factor")
            {
                Content = JsonContent.Create(new { code, password })
            }, cancellationToken);
        return response.IsSuccessStatusCode;
    }

    public async Task<bool> TryRestoreSessionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await session.RefreshLock.WaitAsync(cancellationToken);
            try
            {
                using var response = await http.PostAsJsonAsync("api/auth/refresh", new { }, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return false;

                var result = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
                if (result is null || string.IsNullOrWhiteSpace(result.Token) || result.ExpiresInSeconds <= 0)
                    return false;

                session.SignIn(result.Token, result.ExpiresInSeconds);
                return true;
            }
            finally
            {
                session.RefreshLock.Release();
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or OperationCanceledException or System.Text.Json.JsonException or InvalidOperationException or JSException)
        {
            return false;
        }
    }

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync("api/auth/logout", new { }, cancellationToken);
    }

    public enum PasswordSignInStatus { Success, RequiresTwoFactor, Failed, Error }
    public enum ResetPasswordStatus { Success, InvalidToken, Error }
    public sealed record ResetPasswordOutcome(ResetPasswordStatus Status, string? Token, int ExpiresInSeconds);

    public sealed record PasswordSignInOutcome(PasswordSignInStatus Status, Guid? ChallengeId)
    {
        public static readonly PasswordSignInOutcome Failed = new(PasswordSignInStatus.Failed, null);
        public static readonly PasswordSignInOutcome Error = new(PasswordSignInStatus.Error, null);
    }

    public sealed record AuthMethods(bool LoginLink, bool Password, bool TwoFactor);
    private sealed record PasswordSignInResponse(bool RequiresTwoFactor, Guid? ChallengeId, string? Token, int ExpiresInSeconds);
    private sealed record TokenResponse(string? Token, int ExpiresInSeconds);
    private sealed record ResetPasswordResponse(string? Token, int ExpiresInSeconds);
    public sealed record TwoFactorSetup(string Secret, string OtpAuthUri);
    private sealed record TwoFactorConfirmResponse(IReadOnlyList<string> RecoveryCodes);
}
