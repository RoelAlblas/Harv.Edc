using FluentValidation;

namespace Harv.Edc.Application.Documents;

public sealed class CreateDocumentInputValidator : AbstractValidator<CreateDocumentInput>
{
    public CreateDocumentInputValidator()
    {
        RuleFor(input => input.DocumentNumber)
            .NotEmpty()
            .MaximumLength(450);

        RuleFor(input => input.Title)
            .NotEmpty()
            .MaximumLength(500);

        RuleFor(input => input.Classification)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(input => input.ProjectId)
            .NotEmpty();
    }
}
