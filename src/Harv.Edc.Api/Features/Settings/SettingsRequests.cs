using Harv.Edc.Application.Settings;

namespace Harv.Edc.Api.Features.Settings;

public sealed record UpdateCompanyNameRequest(string? CompanyName);

public sealed record UpdateSiteSettingsRequest(string? CompanyName, string? FaviconUrl, string? LoginBackgroundUrl, string? DefaultLanguage,
    string? ThemeText, string? ThemePanel, string? ThemeCompanyName, string? ThemeInputBorder, string? ThemeInputBackground, string? ThemeInputText,
    string? ThemeAccent, string? ThemeButtonBackground, string? ThemeButtonText, string? ThemeFocus, string? ThemeLoadingTrack, string? ThemeSelectionBackground,
    string? ThemeEmailBackground);

public static class SettingsRequestMapper
{
    public static UpdateCompanySettingsInput ToInput(this UpdateCompanyNameRequest request) =>
        new(request.CompanyName);

    public static UpdateSiteSettingsInput ToInput(this UpdateSiteSettingsRequest request) =>
        new(request.CompanyName, request.FaviconUrl, request.LoginBackgroundUrl, request.DefaultLanguage,
            request.ThemeText, request.ThemePanel, request.ThemeCompanyName, request.ThemeInputBorder, request.ThemeInputBackground, request.ThemeInputText,
            request.ThemeAccent, request.ThemeButtonBackground, request.ThemeButtonText, request.ThemeFocus, request.ThemeLoadingTrack, request.ThemeSelectionBackground,
            request.ThemeEmailBackground);
}
