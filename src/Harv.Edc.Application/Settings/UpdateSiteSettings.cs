using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Settings;

namespace Harv.Edc.Application.Settings;

public sealed record UpdateSiteSettingsInput(string? CompanyName, string? FaviconUrl, string? LoginBackgroundUrl, string? DefaultLanguage,
    string? ThemeText, string? ThemePanel, string? ThemeAccent, string? ThemeSurface, string? ThemeSurfaceText)
    : IRequest<Result<UpdateSiteSettingsResult>>;

public sealed record UpdateSiteSettingsResult(string CompanyName, string FaviconUrl, string LoginBackgroundUrl, string DefaultLanguage,
    string ThemeText, string ThemePanel, string ThemeAccent, string ThemeSurface, string ThemeSurfaceText);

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
        RuleFor(input => input.ThemeAccent).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemeSurface).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
        RuleFor(input => input.ThemeSurfaceText).Must(IsValidHexColor).WithMessage("Theme color must be a valid hex color or rgba value.");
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
                input.ThemeText ?? await settings.GetAsync(SettingKeys.ThemeText, cancellationToken) ?? ThemeDefaults.Text,
                input.ThemePanel ?? await settings.GetAsync(SettingKeys.ThemePanel, cancellationToken) ?? ThemeDefaults.Panel,
                input.ThemeAccent ?? await settings.GetAsync(SettingKeys.ThemeAccent, cancellationToken) ?? ThemeDefaults.Accent,
                input.ThemeSurface ?? await settings.GetAsync(SettingKeys.ThemeSurface, cancellationToken) ?? ThemeDefaults.Surface,
                input.ThemeSurfaceText ?? await settings.GetAsync(SettingKeys.ThemeSurfaceText, cancellationToken) ?? ThemeDefaults.SurfaceText);

            var values = new Dictionary<string, string>
            {
                [SettingKeys.CompanyName] = result.CompanyName,
                [SettingKeys.FaviconUrl] = result.FaviconUrl,
                [SettingKeys.LoginBackgroundUrl] = result.LoginBackgroundUrl,
                [SettingKeys.DefaultLanguage] = result.DefaultLanguage,
                [SettingKeys.ThemeText] = result.ThemeText,
                [SettingKeys.ThemePanel] = result.ThemePanel,
                [SettingKeys.ThemeAccent] = result.ThemeAccent,
                [SettingKeys.ThemeSurface] = result.ThemeSurface,
                [SettingKeys.ThemeSurfaceText] = result.ThemeSurfaceText
            };
            await settings.SetManyAsync(values, cancellationToken);
            return Result<UpdateSiteSettingsResult>.Ok(result);
        });
}
