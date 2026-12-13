using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Settings;

public sealed record GetSiteSettingsInput : IRequest<Result<GetSiteSettingsResult>>;

public sealed record GetSiteSettingsResult(string CompanyName, string FaviconUrl, string LoginBackgroundUrl, string DefaultLanguage,
    string ThemeText, string ThemePanel, string ThemeCompanyName, string ThemeInputBorder, string ThemeInputBackground, string ThemeInputText,
    string ThemeAccent, string ThemeButtonBackground, string ThemeButtonText, string ThemeFocus, string ThemeLoadingTrack, string ThemeSelectionBackground,
    string? ThemeEmailBackground);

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
            await settings.GetAsync(SettingKeys.ThemeCompanyName, cancellationToken) ?? ThemeDefaults.CompanyName,
            await settings.GetAsync(SettingKeys.ThemeInputBorder, cancellationToken) ?? ThemeDefaults.InputBorder,
            await settings.GetAsync(SettingKeys.ThemeInputBackground, cancellationToken) ?? ThemeDefaults.InputBackground,
            await settings.GetAsync(SettingKeys.ThemeInputText, cancellationToken) ?? ThemeDefaults.InputText,
            await settings.GetAsync(SettingKeys.ThemeAccent, cancellationToken) ?? ThemeDefaults.Accent,
            await settings.GetAsync(SettingKeys.ThemeButtonBackground, cancellationToken) ?? ThemeDefaults.ButtonBackground,
            await settings.GetAsync(SettingKeys.ThemeButtonText, cancellationToken) ?? ThemeDefaults.ButtonText,
            await settings.GetAsync(SettingKeys.ThemeFocus, cancellationToken) ?? ThemeDefaults.Focus,
            await settings.GetAsync(SettingKeys.ThemeLoadingTrack, cancellationToken) ?? ThemeDefaults.LoadingTrack,
            await settings.GetAsync(SettingKeys.ThemeSelectionBackground, cancellationToken) ?? ThemeDefaults.SelectionBackground,
            await settings.GetAsync(SettingKeys.ThemeEmailBackground, cancellationToken)));
}
