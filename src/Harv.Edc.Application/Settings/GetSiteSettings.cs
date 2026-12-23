using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Settings;

public sealed record GetSiteSettingsInput : IRequest<Result<GetSiteSettingsResult>>;

public sealed record GetSiteSettingsResult(string CompanyName, string FaviconUrl, string LoginBackgroundUrl, string DefaultLanguage,
    string ThemeText, string ThemePanel, string ThemeAccent, string ThemeSurface, string ThemePage,
    string ThemeDarkText, string ThemeDarkPanel, string ThemeDarkAccent, string ThemeDarkSurface, string ThemeDarkPage);

public sealed class GetSiteSettingsHandler(ISettingsStore settings, ICompanyNameProvider companyName)
    : IRequestHandler<GetSiteSettingsInput, Result<GetSiteSettingsResult>>
{
    public async Task<Result<GetSiteSettingsResult>> HandleAsync(GetSiteSettingsInput input, CancellationToken cancellationToken = default) =>
        Result<GetSiteSettingsResult>.Ok(new GetSiteSettingsResult(
            await companyName.GetAsync(cancellationToken),
            await settings.GetAsync(SettingKeys.FaviconUrl, cancellationToken) ?? "",
            await settings.GetAsync(SettingKeys.LoginBackgroundUrl, cancellationToken) ?? "",
            await settings.GetAsync(SettingKeys.DefaultLanguage, cancellationToken) ?? "",
            await settings.GetAsync(SettingKeys.ThemeText, cancellationToken) ?? ThemeDefaults.Text,
            await settings.GetAsync(SettingKeys.ThemePanel, cancellationToken) ?? ThemeDefaults.Panel,
            await settings.GetAsync(SettingKeys.ThemeAccent, cancellationToken) ?? ThemeDefaults.Accent,
            await settings.GetAsync(SettingKeys.ThemeSurface, cancellationToken) ?? ThemeDefaults.Surface,
            await settings.GetAsync(SettingKeys.ThemePage, cancellationToken) ?? ThemeDefaults.Page,
            await settings.GetAsync(SettingKeys.ThemeDarkText, cancellationToken) ?? ThemeDefaults.DarkText,
            await settings.GetAsync(SettingKeys.ThemeDarkPanel, cancellationToken) ?? ThemeDefaults.DarkPanel,
            await settings.GetAsync(SettingKeys.ThemeDarkAccent, cancellationToken) ?? ThemeDefaults.DarkAccent,
            await settings.GetAsync(SettingKeys.ThemeDarkSurface, cancellationToken) ?? ThemeDefaults.DarkSurface,
            await settings.GetAsync(SettingKeys.ThemeDarkPage, cancellationToken) ?? ThemeDefaults.DarkPage));
}
