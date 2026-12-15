using FluentValidation;

namespace Harv.Edc.Application.Revisions;

public sealed class ArchiveRevisionInputValidator : AbstractValidator<ArchiveRevisionInput>
{
    public ArchiveRevisionInputValidator()
    {
        RuleFor(input => input.Reason).NotEmpty();
    }
}
