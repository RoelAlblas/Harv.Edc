using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;

namespace Harv.Edc.Application.Auth;

public sealed record BeginTwoFactorSetupInput(Guid UserId, string Password) : IRequest<Result<TwoFactorSetupResult>>;

public sealed class BeginTwoFactorSetupInputValidator : AbstractValidator<BeginTwoFactorSetupInput>
{
    public BeginTwoFactorSetupInputValidator()
    {
        RuleFor(input => input.Password).NotEmpty().WithMessage("Password is required.");
    }
}

public sealed class BeginTwoFactorSetupHandler(IPasswordAuthService passwordAuth, IValidator<BeginTwoFactorSetupInput> validator)
    : IRequestHandler<BeginTwoFactorSetupInput, Result<TwoFactorSetupResult>>
{
    public async Task<Result<TwoFactorSetupResult>> HandleAsync(BeginTwoFactorSetupInput input, CancellationToken cancellationToken = default)
    {
        if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
            return error;

        var outcome = await passwordAuth.BeginTwoFactorSetupAsync(input.UserId, input.Password, cancellationToken);
        if (outcome is null)
            return new Error.InvalidCredentials();
        return Result<TwoFactorSetupResult>.Ok(new TwoFactorSetupResult(outcome.Secret, outcome.OtpAuthUri));
    }
}

public sealed record ConfirmTwoFactorSetupInput(Guid UserId, string Code) : IRequest<Result<TwoFactorConfirmResult>>;

public sealed class ConfirmTwoFactorSetupInputValidator : AbstractValidator<ConfirmTwoFactorSetupInput>
{
    public ConfirmTwoFactorSetupInputValidator()
    {
        RuleFor(input => input.Code).NotEmpty().WithMessage("Code is required.");
    }
}

public sealed class ConfirmTwoFactorSetupHandler(IPasswordAuthService passwordAuth, IValidator<ConfirmTwoFactorSetupInput> validator)
    : IRequestHandler<ConfirmTwoFactorSetupInput, Result<TwoFactorConfirmResult>>
{
    public async Task<Result<TwoFactorConfirmResult>> HandleAsync(ConfirmTwoFactorSetupInput input, CancellationToken cancellationToken = default)
    {
        if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
            return error;

        var outcome = await passwordAuth.ConfirmTwoFactorSetupAsync(input.UserId, input.Code, cancellationToken);
        if (outcome is null)
            return new Error.InvalidCredentials();
        return Result<TwoFactorConfirmResult>.Ok(new TwoFactorConfirmResult(outcome.RecoveryCodes));
    }
}

public sealed record DisableTwoFactorInput(Guid UserId, string Code, string Password) : IRequest<Result<DisableTwoFactorResult>>;

public sealed class DisableTwoFactorInputValidator : AbstractValidator<DisableTwoFactorInput>
{
    public DisableTwoFactorInputValidator()
    {
        RuleFor(input => input.Code).NotEmpty().WithMessage("Code is required.");
        RuleFor(input => input.Password).NotEmpty().WithMessage("Password is required.");
    }
}

public sealed class DisableTwoFactorHandler(IPasswordAuthService passwordAuth, IValidator<DisableTwoFactorInput> validator)
    : IRequestHandler<DisableTwoFactorInput, Result<DisableTwoFactorResult>>
{
    public async Task<Result<DisableTwoFactorResult>> HandleAsync(DisableTwoFactorInput input, CancellationToken cancellationToken = default)
    {
        if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
            return error;

        if (!await passwordAuth.DisableTwoFactorAsync(input.UserId, input.Code, input.Password, cancellationToken))
            return new Error.InvalidCredentials();
        return Result<DisableTwoFactorResult>.Ok(new DisableTwoFactorResult());
    }
}
