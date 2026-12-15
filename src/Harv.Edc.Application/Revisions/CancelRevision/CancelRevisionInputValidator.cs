using FluentValidation;

namespace Harv.Edc.Application.Revisions;

public sealed class CancelRevisionInputValidator : AbstractValidator<CancelRevisionInput>
{
    public CancelRevisionInputValidator()
    {
        RuleFor(input => input.Reason).NotEmpty();
    }
}
