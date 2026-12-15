using FluentValidation;

namespace Harv.Edc.Application.Revisions;

public sealed class ReleaseRevisionInputValidator : AbstractValidator<ReleaseRevisionInput>
{
    public ReleaseRevisionInputValidator()
    {
        RuleFor(input => input.Reason).NotEmpty();
    }
}
