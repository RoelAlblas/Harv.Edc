using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Settings;
using Microsoft.AspNetCore.Localization;

namespace Harv.Edc.Api.Localization;

// Applies the administrator's default language only when the request has no Accept-Language header.
public sealed class StoredDefaultLanguageCultureProvider : RequestCultureProvider
{
    public override async Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        if (httpContext.Request.Headers.ContainsKey("Accept-Language"))
            return null;

        var settings = httpContext.RequestServices.GetRequiredService<ISettingsStore>();
        var language = await settings.GetAsync(SettingKeys.DefaultLanguage, httpContext.RequestAborted);
        return language is "en" or "nl" ? new ProviderCultureResult(language) : null;
    }
}
