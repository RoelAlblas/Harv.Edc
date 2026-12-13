using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Settings;

namespace Harv.Edc.Application.Settings;

public sealed record UpdateSiteSettingsInput(string? CompanyName, string? FaviconUrl, string? LoginBackgroundUrl, string? DefaultLanguage,
    string? ThemeText, string? ThemePanel, string? ThemeCompanyName, string? ThemeInputBorder, string? ThemeInputBackground, string? ThemeInputText,
    string? ThemeAccent, string? ThemeButtonBackground, string? ThemeButtonText, string? ThemeFocus, string? ThemeLoadingTrack, string? ThemeSelectionBackground,
    string? ThemeEmailBackground)
    : IRequest<Result<UpdateSiteSettingsResult>>;

public sealed record UpdateSiteSettingsResult(string CompanyName, string FaviconUrl, string LoginBackgroundUrl, string DefaultLanguage,
    string ThemeText, string ThemePanel, string ThemeCompanyName, string ThemeInputBorder, string ThemeInputBackground, string ThemeInputText,
    string ThemeAccent, string ThemeButtonBackground, string ThemeButtonText, string ThemeFocus, string ThemeLoadingTrack, string ThemeSelectionBackground,
    string? ThemeEmailBackground);

public sealed class UpdateSiteSettingsValidator : AbstractValidator<UpdateSiteSettingsInput>
{
    public UpdateSiteSettingsValidator()
    {
        RuleFor(input => input.CompanyName).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Company name is required.")
            .Must(name => name!.Trim().Length <= 100 && !name.Any(char.IsControl))
            .WithMessage("Company name must be a single line of at most 100 characters.");
        RuleFor(input => input.FaviconUrl).Must(IsImageUrl).WithMessage("Image URL must be an absolute HTTPS URL without credentials and at most 2048 characters.");
        RuleFor(input => input.LoginBackgroundUrl).Must(IsImageUrl).WithMessage("Image URL must be an absolute HTTPS URL without credentials and at most 2048 characters.");
        RuleFor(input => input.DefaultLanguage).Must(language => language is null or "" or "en" or "nl")
            .WithMessage("Default language must be English, Dutch, or browser language.");
        RuleFor(input => input.ThemeText).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemePanel).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemeCompanyName).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemeInputBorder).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemeInputBackground).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemeInputText).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemeAccent).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemeButtonBackground).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemeButtonText).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemeFocus).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemeLoadingTrack).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemeSelectionBackground).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemeEmailBackground).Must(color => color is null || ThemeColor.IsValid(color)).WithMessage("Email background must be a valid hex color or RGB/RGBA value.");
    }

    private static bool IsImageUrl(string? value) => string.IsNullOrEmpty(value) ||
        (value.Length <= 2048 && !value.Any(char.IsWhiteSpace) && !value.Any(char.IsControl) &&
         Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo));

    private static bool IsValidHexColor(string? color) => string.IsNullOrEmpty(color) || ThemeColor.IsValid(color);
}

public sealed class UpdateSiteSettingsHandler(ISettingsStore settings, IValidator<UpdateSiteSettingsInput> validator)
    : IRequestHandler<UpdateSiteSettingsInput, Result<UpdateSiteSettingsResult>>
{
    public Task<Result<UpdateSiteSettingsResult>> HandleAsync(UpdateSiteSettingsInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<UpdateSiteSettingsResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            var result = new UpdateSiteSettingsResult(
                input.CompanyName!.Trim(), 
                input.FaviconUrl ?? "", 
                input.LoginBackgroundUrl ?? "", 
                input.DefaultLanguage ?? "",
                input.ThemeText ?? ThemeDefaults.Text,
                input.ThemePanel ?? ThemeDefaults.Panel,
                input.ThemeCompanyName ?? ThemeDefaults.CompanyName,
                input.ThemeInputBorder ?? ThemeDefaults.InputBorder,
                input.ThemeInputBackground ?? ThemeDefaults.InputBackground,
                input.ThemeInputText ?? ThemeDefaults.InputText,
                input.ThemeAccent ?? ThemeDefaults.Accent,
                input.ThemeButtonBackground ?? ThemeDefaults.ButtonBackground,
                input.ThemeButtonText ?? ThemeDefaults.ButtonText,
                input.ThemeFocus ?? ThemeDefaults.Focus,
                input.ThemeLoadingTrack ?? ThemeDefaults.LoadingTrack,
                input.ThemeSelectionBackground ?? ThemeDefaults.SelectionBackground,
                input.ThemeEmailBackground ?? await settings.GetAsync(SettingKeys.ThemeEmailBackground, cancellationToken));

            var values = new Dictionary<string, string>
            {
                [SettingKeys.CompanyName] = result.CompanyName,
                [SettingKeys.FaviconUrl] = result.FaviconUrl,
                [SettingKeys.LoginBackgroundUrl] = result.LoginBackgroundUrl,
                [SettingKeys.DefaultLanguage] = result.DefaultLanguage,
                [SettingKeys.ThemeText] = result.ThemeText,
                [SettingKeys.ThemePanel] = result.ThemePanel,
                [SettingKeys.ThemeCompanyName] = result.ThemeCompanyName,
                [SettingKeys.ThemeInputBorder] = result.ThemeInputBorder,
                [SettingKeys.ThemeInputBackground] = result.ThemeInputBackground,
                [SettingKeys.ThemeInputText] = result.ThemeInputText,
                [SettingKeys.ThemeAccent] = result.ThemeAccent,
                [SettingKeys.ThemeButtonBackground] = result.ThemeButtonBackground,
                [SettingKeys.ThemeButtonText] = result.ThemeButtonText,
                [SettingKeys.ThemeFocus] = result.ThemeFocus,
                [SettingKeys.ThemeLoadingTrack] = result.ThemeLoadingTrack,
                [SettingKeys.ThemeSelectionBackground] = result.ThemeSelectionBackground
            };
            if (result.ThemeEmailBackground is not null)
                values[SettingKeys.ThemeEmailBackground] = result.ThemeEmailBackground;
            await settings.SetManyAsync(values, cancellationToken);
            return Result<UpdateSiteSettingsResult>.Ok(result);
        });
}
