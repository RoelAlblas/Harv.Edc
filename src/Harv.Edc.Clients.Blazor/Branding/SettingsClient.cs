using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Contracts.Settings;

namespace Harv.Edc.Clients.Blazor.Branding;

public sealed class SettingsClient(HttpClient http)
{
    public async Task<SiteSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync("api/settings", cancellationToken);
        EnsureSuccess(response);
        return Validate(await response.Content.ReadFromJsonAsync(SettingsJsonContext.Default.SiteSettings, cancellationToken));
    }

    public async Task<SiteSettings> UpdateAsync(SiteSettings settings, CancellationToken cancellationToken = default)
    {
        using var response = await http.PutAsJsonAsync("api/settings", settings, SettingsJsonContext.Default.SiteSettings, cancellationToken);
        EnsureSuccess(response);
        return Validate(await response.Content.ReadFromJsonAsync(SettingsJsonContext.Default.SiteSettings, cancellationToken));
    }

    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new AdministrationException(response.StatusCode);
    }

    private static SiteSettings Validate(SiteSettings? settings) =>
        settings is not null && !string.IsNullOrWhiteSpace(settings.CompanyName) && settings.CompanyName.Length <= 100 && !settings.CompanyName.Any(char.IsControl) &&
        settings.FaviconUrl is not null && SiteBranding.IsValidUrl(settings.FaviconUrl) &&
        settings.LoginBackgroundUrl is not null && SiteBranding.IsValidUrl(settings.LoginBackgroundUrl) && settings.DefaultLanguage is "" or "en" or "nl" &&
        IsValidHexColor(settings.ThemeText) && IsValidHexColor(settings.ThemePanel) && IsValidHexColor(settings.ThemeCompanyName) &&
        IsValidHexColor(settings.ThemeInputBorder) && IsValidHexColor(settings.ThemeInputBackground) && IsValidHexColor(settings.ThemeInputText) &&
        IsValidHexColor(settings.ThemeAccent) && IsValidHexColor(settings.ThemeButtonBackground) && IsValidHexColor(settings.ThemeButtonText) &&
        IsValidHexColor(settings.ThemeFocus) && IsValidHexColor(settings.ThemeLoadingTrack) && IsValidHexColor(settings.ThemeSelectionBackground) &&
        IsValidHexColor(settings.ThemeEmailBackground)
            ? settings : throw new JsonException("The settings response is invalid.");

    private static bool IsValidHexColor(string? color) => string.IsNullOrEmpty(color) || ThemeColor.IsValid(color);
}

public sealed record SiteSettings(string CompanyName, string FaviconUrl, string LoginBackgroundUrl, string DefaultLanguage,
    string ThemeText, string ThemePanel, string ThemeCompanyName, string ThemeInputBorder, string ThemeInputBackground, string ThemeInputText,
    string ThemeAccent, string ThemeButtonBackground, string ThemeButtonText, string ThemeFocus, string ThemeLoadingTrack, string ThemeSelectionBackground,
    string? ThemeEmailBackground);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(SiteSettings))]
internal partial class SettingsJsonContext : JsonSerializerContext;
