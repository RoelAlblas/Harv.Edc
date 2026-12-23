using System.Security.Cryptography;
using System.Text;
using System.Data;
using System.Globalization;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Settings;
using Harv.Edc.Contracts;
using Harv.Edc.Domain.Users;
using Harv.Edc.Infrastructure.Email;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Harv.Edc.Infrastructure.Auth;

public sealed class PasswordAuthService(
    EdcDbContext dbContext,
    IPasswordHasher passwordHasher,
    ITotpService totpService,
    ITokenIssuer tokenIssuer,
    IEmailService emailService,
    IConfiguration configuration,
    ICompanyNameProvider branding,
    ISettingsStore settings,
    IOptions<EmailThemeOptions> emailTheme,
    ISecretProtector secretProtector,
    IUnitOfWork unitOfWork) : IPasswordAuthService
{
    private static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ActivationTokenLifetime = TimeSpan.FromDays(7);
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);
    private const int RecoveryCodeCount = 10;
    private static readonly string DummyPasswordHash = new Pbkdf2PasswordHasher().Hash("dummy-password");

    public async Task<PasswordSignInOutcome> SignInAsync(string usernameOrEmail, string password, CancellationToken cancellationToken = default)
    {
        if (!await IsMethodEnabledAsync(SettingKeys.AuthMethodPassword, cancellationToken))
            return new PasswordSignInOutcome(PasswordSignInStatus.MethodNotAllowed, null, null);

        var normalized = usernameOrEmail.Trim().ToLowerInvariant();
        var user = await dbContext.Users.SingleOrDefaultAsync(candidate =>
            (candidate.Email.ToLower() == normalized || candidate.Username.ToLower() == normalized) && candidate.IsActive,
            cancellationToken);
        if (user is null || user.PasswordHash is null)
        {
            // Equalize response timing so unknown accounts are not distinguishable.
            passwordHasher.Verify(password, DummyPasswordHash);
            return new PasswordSignInOutcome(PasswordSignInStatus.InvalidCredentials, null, null);
        }
        var passwordValid = passwordHasher.Verify(password, user.PasswordHash);
        if (user.IsLockedOut(DateTimeOffset.UtcNow))
            return new PasswordSignInOutcome(PasswordSignInStatus.LockedOut, null, null);
        if (!passwordValid)
        {
            user.RecordFailedAccess(MaxFailedAttempts, LockoutDuration);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new PasswordSignInOutcome(PasswordSignInStatus.InvalidCredentials, null, null);
        }

        if (user.TwoFactorEnabled && await IsMethodEnabledAsync(SettingKeys.AuthMethodTwoFactor, cancellationToken))
        {
            var challenge = new TwoFactorChallenge(user.Id, DateTimeOffset.UtcNow.Add(ChallengeLifetime));
            dbContext.TwoFactorChallenges.Add(challenge);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new PasswordSignInOutcome(PasswordSignInStatus.RequiresTwoFactor, challenge.Id, null);
        }

        user.ResetFailedAccess();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new PasswordSignInOutcome(PasswordSignInStatus.Success, null, await IssueTokenAsync(user, cancellationToken));
    }

    public async Task<AuthToken?> CompleteTwoFactorAsync(Guid challengeId, string code, CancellationToken cancellationToken = default)
    {
        if (!await IsMethodEnabledAsync(SettingKeys.AuthMethodTwoFactor, cancellationToken))
            return null;

        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        var challenge = await dbContext.TwoFactorChallenges
            .SingleOrDefaultAsync(candidate => candidate.Id == challengeId, cancellationToken);
        if (challenge is null || challenge.ConsumedAtUtc is not null || challenge.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            return null;

        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == challenge.UserId && candidate.IsActive, cancellationToken);
        if (user is null || !user.TwoFactorEnabled || user.TwoFactorSecret is null || user.IsLockedOut(DateTimeOffset.UtcNow))
            return null;

        if (!totpService.Validate(secretProtector.Unprotect(user.TwoFactorSecret), code))
        {
            if (!await TryConsumeRecoveryCodeAsync(user.Id, code, cancellationToken))
            {
                user.RecordFailedAccess(MaxFailedAttempts, LockoutDuration);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                if (transaction is not null)
                    await transaction.CommitAsync(cancellationToken);
                return null;
            }
        }

        challenge.Consume();
        user.ResetFailedAccess();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
            await transaction.CommitAsync(cancellationToken);
        return await IssueTokenAsync(user, cancellationToken);
    }

    public async Task RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var companyName = await branding.GetAsync(cancellationToken);
        var theme = await GetEmailThemeAsync(cancellationToken);
        var dutch = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "nl";
        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Email.ToLower() == normalizedEmail && candidate.IsActive,
            cancellationToken);
        if (user is null)
        {
            await emailService.SendAsync(
                normalizedEmail,
                dutch ? $"Je aanmeldverzoek voor {companyName}" : $"Your {companyName} sign-in request",
                dutch ? $"Er is geen actief {companyName}-account voor dit e-mailadres. Neem contact op met je beheerder als je toegang nodig hebt. Als je dit niet hebt aangevraagd, kun je deze e-mail negeren." :
                    $"There is no active {companyName} account for this email address. Please contact your administrator if you need access. If you did not request this, you can ignore this email.",
                LoginEmailTemplate.NoAccount(companyName, theme),
                cancellationToken);
            return;
        }

        var rawToken = await IssueResetTokenAsync(user, ResetTokenLifetime, cancellationToken);
        var activationUri = BuildTokenUri(rawToken, dutch, "reset");

        await emailService.SendAsync(
            user.Email,
            dutch ? $"Je wachtwoord-reset voor {companyName}" : $"Your {companyName} password reset",
            dutch ? $"Gebruik deze eenmalige link om een nieuw wachtwoord in te stellen voor {companyName}. De link verloopt na 15 minuten.\n\n{activationUri}" :
                $"Use this one-time link to set a new password for {companyName}. It expires in 15 minutes.\n\n{activationUri}",
            LoginEmailTemplate.PasswordReset(activationUri, companyName, theme),
            cancellationToken);
    }

    public async Task<AccountActivationStatus> SendAccountActivationAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (!await IsMethodEnabledAsync(SettingKeys.AuthMethodPassword, cancellationToken))
            return AccountActivationStatus.MethodDisabled;

        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == userId && candidate.IsActive, cancellationToken);
        if (user is null)
            return AccountActivationStatus.UserNotFound;
        if (user.PasswordHash is not null)
            return AccountActivationStatus.AlreadyActivated;

        var companyName = await branding.GetAsync(cancellationToken);
        var theme = await GetEmailThemeAsync(cancellationToken);
        var dutch = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "nl";
        var rawToken = await IssueResetTokenAsync(user, ActivationTokenLifetime, cancellationToken);
        var activationUri = BuildTokenUri(rawToken, dutch, "setup");

        await emailService.SendAsync(
            user.Email,
            dutch ? $"Activeer je account voor {companyName}" : $"Activate your {companyName} account",
            dutch ? $"Er is een {companyName}-account voor je aangemaakt. Gebruik deze eenmalige link om je wachtwoord in te stellen. De link verloopt na 7 dagen.\n\n{activationUri}" :
                $"A {companyName} account has been created for you. Use this one-time link to set your password. It expires in 7 days.\n\n{activationUri}",
            LoginEmailTemplate.AccountActivation(activationUri, companyName, theme),
            cancellationToken);
        return AccountActivationStatus.Sent;
    }

    private async Task<string> IssueResetTokenAsync(User user, TimeSpan lifetime, CancellationToken cancellationToken)
    {
        var outstanding = await dbContext.PasswordResetTokens
            .Where(token => token.UserId == user.Id && token.ConsumedAtUtc == null)
            .ToListAsync(cancellationToken);
        dbContext.PasswordResetTokens.RemoveRange(outstanding);

        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
        dbContext.PasswordResetTokens.Add(new PasswordResetToken(user.Id, tokenHash, DateTimeOffset.UtcNow.Add(lifetime)));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return rawToken;
    }

    private Uri BuildTokenUri(string rawToken, bool dutch, string purpose)
    {
        var builder = new UriBuilder(GetResetUri());
        var separator = string.IsNullOrEmpty(builder.Query) ? string.Empty : "&";
        builder.Query = builder.Query.TrimStart('?') + separator + "token=" + Uri.EscapeDataString(rawToken) +
            "&language=" + (dutch ? "nl" : "en") + "&purpose=" + purpose;
        return builder.Uri;
    }

    public async Task<PasswordResetOutcome?> ResetPasswordAsync(string token, string newPassword, CancellationToken cancellationToken = default)
    {
        if (!PasswordPolicy.IsStrongEnough(newPassword))
            return null;

        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        var resetToken = await dbContext.PasswordResetTokens
            .SingleOrDefaultAsync(candidate => candidate.TokenHash == tokenHash, cancellationToken);
        if (resetToken is null || resetToken.ConsumedAtUtc is not null || resetToken.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            return null;

        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == resetToken.UserId && candidate.IsActive, cancellationToken);
        if (user is null)
            return null;

        resetToken.Consume();
        user.SetPassword(passwordHasher.Hash(newPassword));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
            await transaction.CommitAsync(cancellationToken);

        // A session is issued only when the account has no enrolled second
        // factor; otherwise e-mail possession alone would bypass the TOTP step.
        return new PasswordResetOutcome(user.TwoFactorEnabled ? null : await IssueTokenAsync(user, cancellationToken));
    }

    public async Task<bool> ChangePasswordAsync(Guid userId, string? currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        if (!PasswordPolicy.IsStrongEnough(newPassword))
            return false;

        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == userId && candidate.IsActive, cancellationToken);
        if (user is null || user.IsLockedOut(DateTimeOffset.UtcNow))
            return false;
        if (user.PasswordHash is not null && (currentPassword is null || !passwordHasher.Verify(currentPassword, user.PasswordHash)))
        {
            user.RecordFailedAccess(MaxFailedAttempts, LockoutDuration);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return false;
        }

        user.SetPassword(passwordHasher.Hash(newPassword));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<TwoFactorSetupOutcome?> BeginTwoFactorSetupAsync(Guid userId, string password, CancellationToken cancellationToken = default)
    {
        if (!await IsMethodEnabledAsync(SettingKeys.AuthMethodTwoFactor, cancellationToken))
            return null;

        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == userId && candidate.IsActive, cancellationToken);
        if (user is null || user.PasswordHash is null)
            return null;
        if (!passwordHasher.Verify(password, user.PasswordHash))
        {
            user.RecordFailedAccess(MaxFailedAttempts, LockoutDuration);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return null;
        }

        var secret = totpService.GenerateSecret();
        user.SetTwoFactorSecret(secretProtector.Protect(secret));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var companyName = await branding.GetAsync(cancellationToken);
        return new TwoFactorSetupOutcome(secret, totpService.BuildUri(secret, companyName, user.Email));
    }

    public async Task<TwoFactorConfirmOutcome?> ConfirmTwoFactorSetupAsync(Guid userId, string code, CancellationToken cancellationToken = default)
    {
        if (!await IsMethodEnabledAsync(SettingKeys.AuthMethodTwoFactor, cancellationToken))
            return null;

        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == userId && candidate.IsActive, cancellationToken);
        if (user is null || user.TwoFactorSecret is null || !totpService.Validate(secretProtector.Unprotect(user.TwoFactorSecret), code))
            return null;

        user.EnableTwoFactor();

        var existing = await dbContext.UserRecoveryCodes
            .Where(recovery => recovery.UserId == user.Id)
            .ToListAsync(cancellationToken);
        dbContext.UserRecoveryCodes.RemoveRange(existing);

        var recoveryCodes = Enumerable.Range(0, RecoveryCodeCount)
            .Select(_ => GenerateRecoveryCode())
            .ToArray();
        foreach (var recoveryCode in recoveryCodes)
        {
            dbContext.UserRecoveryCodes.Add(new UserRecoveryCode(user.Id, secretProtector.KeyedHash(recoveryCode)));
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new TwoFactorConfirmOutcome(recoveryCodes);
    }

    public async Task<bool> DisableTwoFactorAsync(Guid userId, string code, string password, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == userId && candidate.IsActive, cancellationToken);
        if (user is null || !user.TwoFactorEnabled || user.TwoFactorSecret is null || user.PasswordHash is null)
            return false;
        if (!passwordHasher.Verify(password, user.PasswordHash))
        {
            user.RecordFailedAccess(MaxFailedAttempts, LockoutDuration);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return false;
        }
        if (!totpService.Validate(secretProtector.Unprotect(user.TwoFactorSecret), code) && !await TryConsumeRecoveryCodeAsync(user.Id, code, cancellationToken))
            return false;

        user.DisableTwoFactor();
        var existing = await dbContext.UserRecoveryCodes
            .Where(recovery => recovery.UserId == user.Id)
            .ToListAsync(cancellationToken);
        dbContext.UserRecoveryCodes.RemoveRange(existing);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<bool> IsMethodEnabledAsync(string key, CancellationToken cancellationToken)
    {
        var value = await settings.GetAsync(key, cancellationToken);
        return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<bool> TryConsumeRecoveryCodeAsync(Guid userId, string code, CancellationToken cancellationToken)
    {
        var hash = secretProtector.KeyedHash(code);
        var recovery = await dbContext.UserRecoveryCodes
            .SingleOrDefaultAsync(candidate => candidate.UserId == userId && candidate.CodeHash == hash && candidate.ConsumedAtUtc == null,
                cancellationToken);
        if (recovery is null)
            return false;
        recovery.Consume();
        return true;
    }

    private static string GenerateRecoveryCode()
    {
        var value = Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
        return $"{value[..4]}-{value[4..8]}-{value[8..12]}-{value[12..]}";
    }

    private Uri GetResetUri()
    {
        if (Uri.TryCreate(configuration["Email:PasswordResetUrl"], UriKind.Absolute, out var resetUri))
            return resetUri;
        if (Uri.TryCreate(configuration["Email:LoginUrl"], UriKind.Absolute, out var loginUri))
            return new Uri(loginUri, "/reset-password");
        throw new InvalidOperationException("Email:PasswordResetUrl or Email:LoginUrl must be configured as an absolute URL.");
    }

    private async Task<EmailThemeOptions> GetEmailThemeAsync(CancellationToken cancellationToken)
    {
        var defaults = emailTheme.Value;
        async Task<string> ColorAsync(string key, string fallback)
        {
            var value = await settings.GetAsync(key, cancellationToken);
            return string.IsNullOrEmpty(value) ? fallback : value;
        }

        var theme = new EmailThemeOptions
        {
            Background = await ColorAsync(SettingKeys.ThemePanel, defaults.Background),
            Panel = await ColorAsync(SettingKeys.ThemePanel, defaults.Panel),
            Border = await ColorAsync(SettingKeys.ThemeAccent, defaults.Border),
            Text = await ColorAsync(SettingKeys.ThemeText, defaults.Text),
            Accent = await ColorAsync(SettingKeys.ThemeAccent, defaults.Accent),
            ButtonBackground = await ColorAsync(SettingKeys.ThemeAccent, defaults.ButtonBackground),
            ButtonBorder = await ColorAsync(SettingKeys.ThemeAccent, defaults.ButtonBorder),
            ButtonText = await ColorAsync(SettingKeys.ThemePanel, defaults.ButtonText),
            Link = await ColorAsync(SettingKeys.ThemeAccent, defaults.Link),
            LogoUrl = defaults.LogoUrl
        };
        if (!theme.IsValid())
            throw new InvalidOperationException("The saved email theme contains invalid colors.");
        return theme;
    }

    private async Task<AuthToken> IssueTokenAsync(User user, CancellationToken cancellationToken)
    {
        var roles = await (
            from assignment in dbContext.UserRoles
            join role in dbContext.Roles on assignment.RoleId equals role.Id
            where assignment.UserId == user.Id
            select role.Name).ToArrayAsync(cancellationToken);

        var permissions = await (
            from userRole in dbContext.UserRoles
            join rolePermission in dbContext.RolePermissions on userRole.RoleId equals rolePermission.RoleId
            join permission in dbContext.Permissions on rolePermission.PermissionId equals permission.Id
            where userRole.UserId == user.Id
            select permission.Key).ToArrayAsync(cancellationToken);

        return await tokenIssuer.CreateTokenAsync(user.Id, user.Username, user.Email, roles, permissions, cancellationToken);
    }
}
