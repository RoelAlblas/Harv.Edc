using FluentValidation;

namespace Harv.Edc.Application.Auth;

public sealed class TokenRequestValidator : AbstractValidator<TokenRequest>
{
    public TokenRequestValidator() => RuleFor(input => input.Token).NotEmpty().WithMessage("Token is required.");
}
