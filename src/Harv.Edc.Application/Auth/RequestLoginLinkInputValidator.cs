using System.ComponentModel.DataAnnotations;
using FluentValidation;

namespace Harv.Edc.Application.Auth;

public sealed class RequestLoginLinkInputValidator : AbstractValidator<RequestLoginLinkInput>
{
    public RequestLoginLinkInputValidator()
    {
        RuleFor(input => input.Email).NotEmpty().WithMessage("Email is required.");
        RuleFor(input => input.Email).Must(email => new EmailAddressAttribute().IsValid(email))
            .When(input => !string.IsNullOrWhiteSpace(input.Email))
            .WithMessage("Email is invalid.");
    }
}
