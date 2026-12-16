using System.Globalization;
using System.Text.Encodings.Web;

namespace Harv.Edc.Infrastructure.Email;

public static class LoginEmailTemplate
{
    public static string SignIn(Uri loginUri, string companyName, EmailThemeOptions? theme = null)
    {
        theme = ValidateTheme(theme);
        var link = HtmlEncoder.Default.Encode(loginUri.AbsoluteUri);
        var name = HtmlEncoder.Default.Encode(companyName);
        if (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "nl")
            return Layout(name, "Je aanmeldlink", theme, $"""
                <p style="margin:0 0 24px;line-height:1.6;">Gebruik deze eenmalige link om je aan te melden bij {name}. De link verloopt na 15 minuten.</p>
                <p style="margin:0 0 24px;"><a href="{link}" style="display:inline-block;padding:14px 28px;border:1px solid {theme.ButtonBorder};border-radius:6px;background-color:{theme.ButtonBackground};color:{theme.ButtonText};font-weight:bold;text-decoration:none;">Aanmelden</a></p>
                <p style="margin:0 0 8px;line-height:1.6;">Als de knop niet werkt, kopieer dan deze link naar je browser:</p>
                <p style="margin:0 0 24px;overflow-wrap:anywhere;word-break:break-all;"><a href="{link}" style="color:{theme.Link};">{link}</a></p>
                <p style="margin:0;line-height:1.6;">Als je deze link niet hebt aangevraagd, kun je deze e-mail negeren.</p>
                """);
        return Layout(name, "Your sign-in link", theme, $"""
            <p style="margin:0 0 24px;line-height:1.6;">Use this one-time link to sign in to {name}. It expires in 15 minutes.</p>
            <p style="margin:0 0 24px;"><a href="{link}" style="display:inline-block;padding:14px 28px;border:1px solid {theme.ButtonBorder};border-radius:6px;background-color:{theme.ButtonBackground};color:{theme.ButtonText};font-weight:bold;text-decoration:none;">Sign in</a></p>
            <p style="margin:0 0 8px;line-height:1.6;">If the button does not work, copy this link into your browser:</p>
            <p style="margin:0 0 24px;overflow-wrap:anywhere;word-break:break-all;"><a href="{link}" style="color:{theme.Link};">{link}</a></p>
            <p style="margin:0;line-height:1.6;">If you did not request this link, you can ignore this email.</p>
            """);
    }

    public static string PasswordReset(Uri resetUri, string companyName, EmailThemeOptions? theme = null)
    {
        theme = ValidateTheme(theme);
        var link = HtmlEncoder.Default.Encode(resetUri.AbsoluteUri);
        var name = HtmlEncoder.Default.Encode(companyName);
        if (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "nl")
            return Layout(name, "Je wachtwoord-reset", theme, $"""
                <p style="margin:0 0 24px;line-height:1.6;">Gebruik deze eenmalige link om een nieuw wachtwoord in te stellen voor {name}. De link verloopt na 15 minuten.</p>
                <p style="margin:0 0 24px;"><a href="{link}" style="display:inline-block;padding:14px 28px;border:1px solid {theme.ButtonBorder};border-radius:6px;background-color:{theme.ButtonBackground};color:{theme.ButtonText};font-weight:bold;text-decoration:none;">Wachtwoord instellen</a></p>
                <p style="margin:0 0 8px;line-height:1.6;">Als de knop niet werkt, kopieer dan deze link naar je browser:</p>
                <p style="margin:0 0 24px;overflow-wrap:anywhere;word-break:break-all;"><a href="{link}" style="color:{theme.Link};">{link}</a></p>
                <p style="margin:0;line-height:1.6;">Als je deze reset niet hebt aangevraagd, kun je deze e-mail negeren.</p>
                """);
        return Layout(name, "Your password reset", theme, $"""
            <p style="margin:0 0 24px;line-height:1.6;">Use this one-time link to set a new password for {name}. It expires in 15 minutes.</p>
            <p style="margin:0 0 24px;"><a href="{link}" style="display:inline-block;padding:14px 28px;border:1px solid {theme.ButtonBorder};border-radius:6px;background-color:{theme.ButtonBackground};color:{theme.ButtonText};font-weight:bold;text-decoration:none;">Set password</a></p>
            <p style="margin:0 0 8px;line-height:1.6;">If the button does not work, copy this link into your browser:</p>
            <p style="margin:0 0 24px;overflow-wrap:anywhere;word-break:break-all;"><a href="{link}" style="color:{theme.Link};">{link}</a></p>
            <p style="margin:0;line-height:1.6;">If you did not request this reset, you can ignore this email.</p>
            """);
    }

    public static string AccountActivation(Uri activationUri, string companyName, EmailThemeOptions? theme = null)
    {
        theme = ValidateTheme(theme);
        var link = HtmlEncoder.Default.Encode(activationUri.AbsoluteUri);
        var name = HtmlEncoder.Default.Encode(companyName);
        if (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "nl")
            return Layout(name, "Activeer je account", theme, $"""
                <p style="margin:0 0 24px;line-height:1.6;">Er is een {name}-account voor je aangemaakt. Gebruik deze eenmalige link om je wachtwoord in te stellen. De link verloopt na 7 dagen.</p>
                <p style="margin:0 0 24px;"><a href="{link}" style="display:inline-block;padding:14px 28px;border:1px solid {theme.ButtonBorder};border-radius:6px;background-color:{theme.ButtonBackground};color:{theme.ButtonText};font-weight:bold;text-decoration:none;">Account activeren</a></p>
                <p style="margin:0 0 8px;line-height:1.6;">Als de knop niet werkt, kopieer dan deze link naar je browser:</p>
                <p style="margin:0 0 24px;overflow-wrap:anywhere;word-break:break-all;"><a href="{link}" style="color:{theme.Link};">{link}</a></p>
                <p style="margin:0;line-height:1.6;">Na het instellen van je wachtwoord meld je je aan. Als tweefactorauthenticatie vereist is, richt je die in tijdens het aanmelden.</p>
                """);
        return Layout(name, "Activate your account", theme, $"""
            <p style="margin:0 0 24px;line-height:1.6;">A {name} account has been created for you. Use this one-time link to set your password. It expires in 7 days.</p>
            <p style="margin:0 0 24px;"><a href="{link}" style="display:inline-block;padding:14px 28px;border:1px solid {theme.ButtonBorder};border-radius:6px;background-color:{theme.ButtonBackground};color:{theme.ButtonText};font-weight:bold;text-decoration:none;">Activate account</a></p>
            <p style="margin:0 0 8px;line-height:1.6;">If the button does not work, copy this link into your browser:</p>
            <p style="margin:0 0 24px;overflow-wrap:anywhere;word-break:break-all;"><a href="{link}" style="color:{theme.Link};">{link}</a></p>
            <p style="margin:0;line-height:1.6;">After setting your password you sign in. If two-factor authentication is required, you set it up while signing in.</p>
            """);
    }

    public static string NoAccount(string companyName, EmailThemeOptions? theme = null)
    {
        theme = ValidateTheme(theme);
        var name = HtmlEncoder.Default.Encode(companyName);
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "nl"
            ? Layout(name, "Je aanmeldverzoek", theme, $"""
                <p style="margin:0 0 24px;line-height:1.6;">Er is geen actief {name}-account voor dit e-mailadres. Neem contact op met je beheerder als je toegang nodig hebt.</p>
                <p style="margin:0;line-height:1.6;">Als je dit niet hebt aangevraagd, kun je deze e-mail negeren.</p>
                """)
            : Layout(name, "Your sign-in request", theme, $"""
                <p style="margin:0 0 24px;line-height:1.6;">There is no active {name} account for this email address. Please contact your administrator if you need access.</p>
                <p style="margin:0;line-height:1.6;">If you did not request this, you can ignore this email.</p>
                """);
    }

    private static EmailThemeOptions ValidateTheme(EmailThemeOptions? theme)
    {
        theme ??= new EmailThemeOptions();
        if (!theme.IsValid())
            throw new ArgumentException("Invalid email theme.", nameof(theme));
        return theme;
    }

    private static string Layout(string name, string heading, EmailThemeOptions theme, string content)
    {
        var logo = string.IsNullOrEmpty(theme.LogoUrl) ? string.Empty :
            $"<img src=\"{HtmlEncoder.Default.Encode(theme.LogoUrl)}\" alt=\"\" style=\"max-width:180px;max-height:80px;margin:0 0 16px;\">";
        return $"""
        <!doctype html>
        <html lang="{(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "nl" ? "nl" : "en")}">
        <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"></head>
        <body style="margin:0;padding:0;background-color:{theme.Background};color:{theme.Text};font-family:Arial,sans-serif;">
          <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="background-color:{theme.Background};">
            <tr><td align="center" style="padding:40px 16px;">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="max-width:560px;background-color:{theme.Panel};border:1px solid {theme.Border};">
                <tr><td align="center" style="padding:38px 28px;color:{theme.Text};">
                  {logo}
                  <p style="margin:0 0 16px;color:{theme.Accent};font-size:14px;font-weight:bold;letter-spacing:3px;">{name}</p>
                  <h1 style="margin:0 0 24px;color:{theme.Text};font-size:26px;">{heading}</h1>
                  {content}
                </td></tr>
              </table>
            </td></tr>
          </table>
        </body>
        </html>
        """;
    }
}
