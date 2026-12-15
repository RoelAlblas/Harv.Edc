using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;

namespace Harv.Edc.Application.Auth;

public sealed record PasswordSignInInput(string UsernameOrEmail, string Password) : IRequest<Result<PasswordSignInResult>>;

public sealed class PasswordSignInInputValidator : AbstractValidator<PasswordSignInInput>
{
    public PasswordSignInInputValidator()
    {
        RuleFor(input => input.UsernameOrEmail).NotEmpty().WithMessage("Username or email is required.");
        RuleFor(input => input.Password).NotEmpty().WithMessage("Password is required.");
    }
}

public sealed class PasswordSignInHandler(IPasswordAuthService passwordAuth, IValidator<PasswordSignInInput> validator)
    : IRequestHandler<PasswordSignInInput, Result<PasswordSignInResult>>
{
    public async Task<Result<PasswordSignInResult>> HandleAsync(PasswordSignInInput input, CancellationToken cancellationToken = default)
    {
        if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
            return error;

        var outcome = await passwordAuth.SignInAsync(input.UsernameOrEmail, input.Password, cancellationToken);
        return outcome.Status switch
        {
            PasswordSignInStatus.Success => Result<PasswordSignInResult>.Ok(
                new PasswordSignInResult(false, null, outcome.Token!.Token, outcome.Token.ExpiresInSeconds)),
            PasswordSignInStatus.RequiresTwoFactor => Result<PasswordSignInResult>.Ok(
                new PasswordSignInResult(true, outcome.ChallengeId, null, 0)),
            PasswordSignInStatus.LockedOut => new Error.DomainRuleViolation("The account is temporarily locked. Try again later."),
            PasswordSignInStatus.MethodNotAllowed => new Error.DomainRuleViolation("Password sign-in is not enabled."),
            _ => new Error.InvalidCredentials(),
        };
    }
}
