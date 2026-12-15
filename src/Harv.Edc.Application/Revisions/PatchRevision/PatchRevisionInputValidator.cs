using FluentValidation;

namespace Harv.Edc.Application.Revisions;

public sealed class PatchRevisionInputValidator : AbstractValidator<PatchRevisionInput>
{
    public PatchRevisionInputValidator()
    {
        RuleFor(input => input.Id).NotEmpty();
        RuleFor(input => input.RevisionNumber).NotEmpty().When(input => input.RevisionNumber is not null);
        RuleFor(input => input.FileReference).NotEmpty().When(input => input.FileReference is not null);
        RuleFor(input => input.ChangeReason).MaximumLength(500);
    }
}
