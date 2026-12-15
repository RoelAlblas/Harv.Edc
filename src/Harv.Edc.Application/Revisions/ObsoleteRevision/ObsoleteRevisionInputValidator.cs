using FluentValidation;

namespace Harv.Edc.Application.Revisions;

public sealed class ObsoleteRevisionInputValidator : AbstractValidator<ObsoleteRevisionInput>
{
    public ObsoleteRevisionInputValidator()
    {
        RuleFor(input => input.Reason).NotEmpty();
    }
}
