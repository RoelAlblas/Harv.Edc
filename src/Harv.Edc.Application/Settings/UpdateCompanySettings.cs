using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Settings;

public sealed record UpdateCompanySettingsInput(string? CompanyName) : IRequest<Result<UpdateCompanySettingsResult>>;
public sealed record UpdateCompanySettingsResult(string CompanyName);

public sealed class UpdateCompanySettingsValidator : AbstractValidator<UpdateCompanySettingsInput>
{
    public UpdateCompanySettingsValidator()
    {
        RuleFor(input => input.CompanyName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Company name is required.")
            .Must(name => name!.Trim().Length <= 100 && !name.Any(char.IsControl))
            .WithMessage("Company name must be a single line of at most 100 characters.");
    }
}

public sealed class UpdateCompanySettingsHandler(ISettingsStore settings, IValidator<UpdateCompanySettingsInput> validator)
    : IRequestHandler<UpdateCompanySettingsInput, Result<UpdateCompanySettingsResult>>
{
    public Task<Result<UpdateCompanySettingsResult>> HandleAsync(UpdateCompanySettingsInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<UpdateCompanySettingsResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            var name = input.CompanyName!.Trim();
            await settings.SetAsync(SettingKeys.CompanyName, name, cancellationToken);
            return Result<UpdateCompanySettingsResult>.Ok(new UpdateCompanySettingsResult(name));
        });
}
