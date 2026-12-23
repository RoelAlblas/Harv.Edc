using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;

namespace Harv.Edc.Application.Auth;

public sealed record ResetPasswordInput(string Token, string NewPassword) : IRequest<Result<ResetPasswordResult>>;

public sealed class ResetPasswordInputValidator : AbstractValidator<ResetPasswordInput>
{
    public ResetPasswordInputValidator()
    {
        RuleFor(input => input.Token).NotEmpty().WithMessage("Token is required.");
        RuleFor(input => input.NewPassword).Must(PasswordPolicy.IsStrongEnough)
            .WithMessage($"Password must be at least {PasswordPolicy.MinimumLength} characters and contain uppercase, lowercase and a digit.");
    }
}

public sealed class ResetPasswordHandler(IPasswordAuthService passwordAuth, IValidator<ResetPasswordInput> validator)
    : IRequestHandler<ResetPasswordInput, Result<ResetPasswordResult>>
{
    public async Task<Result<ResetPasswordResult>> HandleAsync(ResetPasswordInput input, CancellationToken cancellationToken = default)
    {
        if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
            return error;

        if (await passwordAuth.ResetPasswordAsync(input.Token, input.NewPassword, cancellationToken) is not { } outcome)
            return new Error.InvalidCredentials();
        return Result<ResetPasswordResult>.Ok(new ResetPasswordResult(outcome.Token?.Token, outcome.Token?.ExpiresInSeconds ?? 0, outcome.Token?.UserId ?? Guid.Empty));
    }
}
