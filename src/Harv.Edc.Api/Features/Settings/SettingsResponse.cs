namespace Harv.Edc.Api.Features.Settings;

public sealed record SettingsResponse(string CompanyName, string FaviconUrl, string LoginBackgroundUrl, string DefaultLanguage,
    string ThemeText, string ThemePanel, string ThemeCompanyName, string ThemeInputBorder, string ThemeInputBackground, string ThemeInputText,
    string ThemeAccent, string ThemeButtonBackground, string ThemeButtonText, string ThemeFocus, string ThemeLoadingTrack, string ThemeSelectionBackground,
    string ThemeEmailBackground);
