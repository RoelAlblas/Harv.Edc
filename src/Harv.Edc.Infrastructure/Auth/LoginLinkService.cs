using System.Security.Cryptography;
using System.Text;
using System.Data;
using System.Globalization;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Settings;
using Harv.Edc.Domain.Users;
using Harv.Edc.Infrastructure.Email;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Harv.Edc.Infrastructure.Auth;

public sealed class LoginLinkService(
    EdcDbContext dbContext,
    IEmailService emailService,
    ITokenIssuer tokenIssuer,
    IConfiguration configuration,
    ICompanyNameProvider branding,
    ISettingsStore settings,
    IOptions<EmailThemeOptions> emailTheme,
    IPasswordAuthService passwordAuth,
    IUnitOfWork unitOfWork) : ILoginLinkService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(15);

    public async Task RequestAsync(string email, CancellationToken cancellationToken = default)
    {
        var methodEnabled = await settings.GetAsync(SettingKeys.AuthMethodLoginLink, cancellationToken);
        if (methodEnabled is not null && !string.Equals(methodEnabled, "true", StringComparison.OrdinalIgnoreCase))
            return;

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

        // A passwordless account may only be entered through the activation
        // link: sign-in via e-mail would bypass the forced password setup.
        if (user.PasswordHash is null && await IsPasswordMethodEnabledAsync(cancellationToken))
        {
            await passwordAuth.SendAccountActivationAsync(user.Id, cancellationToken);
            return;
        }

        var outstanding = await dbContext.LoginLinkTokens
            .Where(token => token.UserId == user.Id && token.ConsumedAtUtc == null)
            .ToListAsync(cancellationToken);
        dbContext.LoginLinkTokens.RemoveRange(outstanding);

        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
        var loginToken = new LoginLinkToken(user.Id, tokenHash, DateTimeOffset.UtcNow.Add(TokenLifetime));

        dbContext.LoginLinkTokens.Add(loginToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var loginUrl = configuration["Email:LoginUrl"];
        if (!Uri.TryCreate(loginUrl, UriKind.Absolute, out var uri))
            throw new InvalidOperationException("Email:LoginUrl must be configured as an absolute URL.");

        var builder = new UriBuilder(uri);
        var separator = string.IsNullOrEmpty(builder.Query) ? string.Empty : "&";
        builder.Query = builder.Query.TrimStart('?') + separator + "token=" + Uri.EscapeDataString(rawToken) +
            "&language=" + (dutch ? "nl" : "en");

        await emailService.SendAsync(
            user.Email,
            dutch ? $"Je aanmeldlink voor {companyName}" : $"Your {companyName} sign-in link",
            dutch ? $"Gebruik deze eenmalige link om je aan te melden bij {companyName}. De link verloopt na 15 minuten.\n\n{builder.Uri}" :
                $"Use this one-time link to sign in to {companyName}. It expires in 15 minutes.\n\n{builder.Uri}",
            LoginEmailTemplate.SignIn(builder.Uri, companyName, theme),
            cancellationToken);
    }

    private async Task<bool> IsPasswordMethodEnabledAsync(CancellationToken cancellationToken)
    {
        var value = await settings.GetAsync(SettingKeys.AuthMethodPassword, cancellationToken);
        return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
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

    public async Task<AuthToken?> ExchangeAsync(string token, CancellationToken cancellationToken = default)
    {
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

        var loginToken = await dbContext.LoginLinkTokens
            .SingleOrDefaultAsync(candidate => candidate.TokenHash == tokenHash, cancellationToken);
        if (loginToken is null || loginToken.ConsumedAtUtc is not null || loginToken.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            return null;

        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == loginToken.UserId && candidate.IsActive,
            cancellationToken);
        if (user is null)
            return null;
        if (user.PasswordHash is null && await IsPasswordMethodEnabledAsync(cancellationToken))
            return null;

        loginToken.Consume();
        await unitOfWork.SaveChangesAsync(cancellationToken);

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

        if (transaction is not null)
            await transaction.CommitAsync(cancellationToken);
        return await tokenIssuer.CreateTokenAsync(user.Id, user.Username, user.Email, roles, permissions, cancellationToken);
    }
}
