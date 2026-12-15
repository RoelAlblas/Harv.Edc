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
            .Must(Harv.Edc.Domain.Documents.DocumentClassifications.IsValid)
            .WithMessage("Classification must be one of the controlled document types.");

        RuleFor(input => input.Origin)
            .MaximumLength(100);

        RuleFor(input => input.ProjectId)
            .NotEmpty();

        RuleFor(input => input.OwnerId)
            .Must(ownerId => ownerId != Guid.Empty)
            .When(input => input.OwnerId.HasValue)
            .WithMessage("Owner ID must not be empty.");
    }
}
