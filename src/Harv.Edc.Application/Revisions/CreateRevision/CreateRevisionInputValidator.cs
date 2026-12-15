using FluentValidation;

namespace Harv.Edc.Application.Revisions;

public sealed class CreateRevisionInputValidator : AbstractValidator<CreateRevisionInput>
{
    public CreateRevisionInputValidator()
    {
        RuleFor(input => input.DocumentId).NotEmpty();
        RuleFor(input => input.RevisionNumber).NotEmpty();
        RuleFor(input => input.FileReference).NotEmpty();
        RuleFor(input => input.ChangeReason).MaximumLength(500);
    }
}
