using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;

namespace Harv.Edc.Application.Settings;

public sealed record GetAuthMethodsInput : IRequest<Result<AuthMethodsResult>>;

public sealed class GetAuthMethodsHandler(ISettingsStore settings)
    : IRequestHandler<GetAuthMethodsInput, Result<AuthMethodsResult>>
{
    public async Task<Result<AuthMethodsResult>> HandleAsync(GetAuthMethodsInput input, CancellationToken cancellationToken = default)
    {
        var loginLink = await settings.GetAsync(SettingKeys.AuthMethodLoginLink, cancellationToken);
        var password = await settings.GetAsync(SettingKeys.AuthMethodPassword, cancellationToken);
        var twoFactor = await settings.GetAsync(SettingKeys.AuthMethodTwoFactor, cancellationToken);
        return Result<AuthMethodsResult>.Ok(new AuthMethodsResult(
            loginLink is null || bool.Parse(loginLink),
            password is not null && bool.Parse(password),
            twoFactor is not null && bool.Parse(twoFactor)));
    }
}

public sealed record UpdateAuthMethodsInput(bool LoginLink, bool Password, bool TwoFactor) : IRequest<Result<AuthMethodsResult>>;

public sealed class UpdateAuthMethodsHandler(ISettingsStore settings)
    : IRequestHandler<UpdateAuthMethodsInput, Result<AuthMethodsResult>>
{
    public async Task<Result<AuthMethodsResult>> HandleAsync(UpdateAuthMethodsInput input, CancellationToken cancellationToken = default)
    {
        var twoFactor = input.TwoFactor;
        var password = input.Password || twoFactor;
        var loginLink = input.LoginLink || password;

        var result = new AuthMethodsResult(loginLink, password, twoFactor);
        var values = new Dictionary<string, string>
        {
            [SettingKeys.AuthMethodLoginLink] = result.LoginLink.ToString(),
            [SettingKeys.AuthMethodPassword] = result.Password.ToString(),
            [SettingKeys.AuthMethodTwoFactor] = result.TwoFactor.ToString()
        };
        await settings.SetManyAsync(values, cancellationToken);
        return Result<AuthMethodsResult>.Ok(result);
    }
}
