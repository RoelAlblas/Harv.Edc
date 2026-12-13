using System.Net.Http.Json;
using Microsoft.JSInterop;

namespace Harv.Edc.Clients.Blazor.Branding;

public sealed class SiteBranding(HttpClient http)
{
    public string? CompanyName { get; private set; }
    public string FaviconUrl { get; private set; } = "";
    public string LoginBackgroundUrl { get; private set; } = "";
    public string DefaultLanguage { get; private set; } = "";
    public event Action? Changed;

    public async Task<SiteSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        var branding = await http.GetFromJsonAsync("api/branding", SettingsJsonContext.Default.SiteSettings, cancellationToken)
            ?? throw new InvalidOperationException("The branding response is empty.");
        Set(branding.CompanyName, branding.FaviconUrl, branding.LoginBackgroundUrl, branding.DefaultLanguage);
        return branding;
    }

    public static async ValueTask ApplyThemeAsync(IJSRuntime js, SiteSettings settings)
    {
        try
        {
            await js.InvokeVoidAsync("harvBranding.applyThemeColors", new
            {
                text = settings.ThemeText,
                panel = settings.ThemePanel,
                companyName = settings.ThemeCompanyName,
                inputBorder = settings.ThemeInputBorder,
                inputBackground = settings.ThemeInputBackground,
                inputText = settings.ThemeInputText,
                accent = settings.ThemeAccent,
                buttonBackground = settings.ThemeButtonBackground,
                buttonText = settings.ThemeButtonText,
                focus = settings.ThemeFocus,
                loadingTrack = settings.ThemeLoadingTrack,
                selectionBackground = settings.ThemeSelectionBackground
            });
        }
        catch (JSException exception)
        {
            throw new InvalidOperationException("Unable to apply site theme colors.", exception);
        }
    }

    public void Set(string? companyName, string? faviconUrl, string? loginBackgroundUrl, string? defaultLanguage)
    {
        if (!IsValidUrl(faviconUrl) || !IsValidUrl(loginBackgroundUrl) || defaultLanguage is not (null or "" or "en" or "nl"))
            throw new InvalidOperationException("The branding response contains invalid site settings.");
        FaviconUrl = faviconUrl ?? "";
        LoginBackgroundUrl = loginBackgroundUrl ?? "";
        DefaultLanguage = defaultLanguage ?? "";
        SetCompanyName(companyName);
    }

    internal static bool IsValidUrl(string? value) => string.IsNullOrEmpty(value) ||
        (value.Length <= 2048 && !value.Any(char.IsWhiteSpace) && !value.Any(char.IsControl) &&
         Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo));

    public void SetCompanyName(string? companyName)
    {
        if (string.IsNullOrWhiteSpace(companyName) || companyName.Length > 100 || companyName.Any(char.IsControl))
            throw new InvalidOperationException("The branding response contains an invalid company name.");
        CompanyName = companyName;
        Changed?.Invoke();
    }
}
