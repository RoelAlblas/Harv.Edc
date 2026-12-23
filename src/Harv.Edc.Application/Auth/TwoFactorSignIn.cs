using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;

namespace Harv.Edc.Application.Auth;

public sealed record TwoFactorSignInInput(Guid ChallengeId, string Code) : IRequest<Result<ExchangeLoginLinkResult>>;

public sealed class TwoFactorSignInInputValidator : AbstractValidator<TwoFactorSignInInput>
{
    public TwoFactorSignInInputValidator()
    {
        RuleFor(input => input.ChallengeId).NotEmpty().WithMessage("Challenge is required.");
        RuleFor(input => input.Code).NotEmpty().WithMessage("Code is required.");
    }
}

public sealed class TwoFactorSignInHandler(IPasswordAuthService passwordAuth, IValidator<TwoFactorSignInInput> validator)
    : IRequestHandler<TwoFactorSignInInput, Result<ExchangeLoginLinkResult>>
{
    public async Task<Result<ExchangeLoginLinkResult>> HandleAsync(TwoFactorSignInInput input, CancellationToken cancellationToken = default)
    {
        if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
            return error;

        var token = await passwordAuth.CompleteTwoFactorAsync(input.ChallengeId, input.Code, cancellationToken);
        if (token is null)
            return new Error.InvalidCredentials();
        return Result<ExchangeLoginLinkResult>.Ok(new ExchangeLoginLinkResult(token.Token, token.ExpiresInSeconds, token.UserId));
    }
}
