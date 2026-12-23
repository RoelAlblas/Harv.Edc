namespace Harv.Edc.Api.Features.Settings;

public sealed record SettingsResponse(string CompanyName, string FaviconUrl, string LoginBackgroundUrl, string DefaultLanguage,
    string ThemeText, string ThemePanel, string ThemeAccent, string ThemeSurface, string ThemePage,
    string ThemeDarkText, string ThemeDarkPanel, string ThemeDarkAccent, string ThemeDarkSurface, string ThemeDarkPage);
