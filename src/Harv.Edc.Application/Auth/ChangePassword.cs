using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;

namespace Harv.Edc.Application.Auth;

public sealed record ChangePasswordInput(Guid UserId, string? CurrentPassword, string NewPassword) : IRequest<Result<ChangePasswordResult>>;

public sealed class ChangePasswordInputValidator : AbstractValidator<ChangePasswordInput>
{
    public ChangePasswordInputValidator()
    {
        RuleFor(input => input.UserId).NotEmpty().WithMessage("User is required.");
        RuleFor(input => input.NewPassword).Must(PasswordPolicy.IsStrongEnough)
            .WithMessage($"Password must be at least {PasswordPolicy.MinimumLength} characters and contain uppercase, lowercase and a digit.");
    }
}

public sealed class ChangePasswordHandler(IPasswordAuthService passwordAuth, IValidator<ChangePasswordInput> validator)
    : IRequestHandler<ChangePasswordInput, Result<ChangePasswordResult>>
{
    public async Task<Result<ChangePasswordResult>> HandleAsync(ChangePasswordInput input, CancellationToken cancellationToken = default)
    {
        if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
            return error;

        if (!await passwordAuth.ChangePasswordAsync(input.UserId, input.CurrentPassword, input.NewPassword, cancellationToken))
            return new Error.InvalidCredentials();
        return Result<ChangePasswordResult>.Ok(new ChangePasswordResult());
    }
}
