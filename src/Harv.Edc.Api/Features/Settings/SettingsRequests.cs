using Harv.Edc.Application.Settings;

namespace Harv.Edc.Api.Features.Settings;

public sealed record UpdateCompanyNameRequest(string? CompanyName);

public sealed record UpdateSiteSettingsRequest(string? CompanyName, string? FaviconUrl, string? LoginBackgroundUrl, string? DefaultLanguage,
    string? ThemeText, string? ThemePanel, string? ThemeAccent, string? ThemeSurface, string? ThemePage,
    string? ThemeDarkText, string? ThemeDarkPanel, string? ThemeDarkAccent, string? ThemeDarkSurface, string? ThemeDarkPage);

public static class SettingsRequestMapper
{
    public static UpdateCompanySettingsInput ToInput(this UpdateCompanyNameRequest request) =>
        new(request.CompanyName);

    public static UpdateSiteSettingsInput ToInput(this UpdateSiteSettingsRequest request) =>
        new(request.CompanyName, request.FaviconUrl, request.LoginBackgroundUrl, request.DefaultLanguage,
            request.ThemeText, request.ThemePanel, request.ThemeAccent, request.ThemeSurface, request.ThemePage,
            request.ThemeDarkText, request.ThemeDarkPanel, request.ThemeDarkAccent, request.ThemeDarkSurface, request.ThemeDarkPage);
}
