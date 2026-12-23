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
            throw new ApiException(response.StatusCode);
    }

    private static SiteSettings Validate(SiteSettings? settings)
    {
        if (settings is null || string.IsNullOrWhiteSpace(settings.CompanyName) || settings.CompanyName.Length > 100 || settings.CompanyName.Any(char.IsControl) ||
            settings.FaviconUrl is null || !SiteBranding.IsValidUrl(settings.FaviconUrl) ||
            settings.LoginBackgroundUrl is null || !SiteBranding.IsValidUrl(settings.LoginBackgroundUrl) || settings.DefaultLanguage is not ("" or "en" or "nl") ||
            !IsValidHexColor(settings.ThemeText) || !IsValidHexColor(settings.ThemePanel) || !IsValidHexColor(settings.ThemeAccent) ||
            !IsValidHexColor(settings.ThemeSurface) || !IsValidHexColor(settings.ThemePage) ||
            !IsValidHexColor(settings.ThemeDarkText) || !IsValidHexColor(settings.ThemeDarkPanel) || !IsValidHexColor(settings.ThemeDarkAccent) ||
            !IsValidHexColor(settings.ThemeDarkSurface) || !IsValidHexColor(settings.ThemeDarkPage))
            throw new JsonException("The settings response is invalid.");
        return settings with
        {
            ThemeText = string.IsNullOrEmpty(settings.ThemeText) ? ThemeDefaults.Text : settings.ThemeText,
            ThemePanel = string.IsNullOrEmpty(settings.ThemePanel) ? ThemeDefaults.Panel : settings.ThemePanel,
            ThemeAccent = string.IsNullOrEmpty(settings.ThemeAccent) ? ThemeDefaults.Accent : settings.ThemeAccent,
            ThemeSurface = string.IsNullOrEmpty(settings.ThemeSurface) ? ThemeDefaults.Surface : settings.ThemeSurface,
            ThemePage = string.IsNullOrEmpty(settings.ThemePage) ? ThemeDefaults.Page : settings.ThemePage,
            ThemeDarkText = string.IsNullOrEmpty(settings.ThemeDarkText) ? ThemeDefaults.DarkText : settings.ThemeDarkText,
            ThemeDarkPanel = string.IsNullOrEmpty(settings.ThemeDarkPanel) ? ThemeDefaults.DarkPanel : settings.ThemeDarkPanel,
            ThemeDarkAccent = string.IsNullOrEmpty(settings.ThemeDarkAccent) ? ThemeDefaults.DarkAccent : settings.ThemeDarkAccent,
            ThemeDarkSurface = string.IsNullOrEmpty(settings.ThemeDarkSurface) ? ThemeDefaults.DarkSurface : settings.ThemeDarkSurface,
            ThemeDarkPage = string.IsNullOrEmpty(settings.ThemeDarkPage) ? ThemeDefaults.DarkPage : settings.ThemeDarkPage
        };
    }

    private static bool IsValidHexColor(string? color) => string.IsNullOrEmpty(color) || ThemeColor.IsValid(color);
}

public sealed record SiteSettings(string CompanyName, string FaviconUrl, string LoginBackgroundUrl, string DefaultLanguage,
    string ThemeText, string ThemePanel, string ThemeAccent, string ThemeSurface, string ThemePage,
    string ThemeDarkText, string ThemeDarkPanel, string ThemeDarkAccent, string ThemeDarkSurface, string ThemeDarkPage);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(SiteSettings))]
internal partial class SettingsJsonContext : JsonSerializerContext;
