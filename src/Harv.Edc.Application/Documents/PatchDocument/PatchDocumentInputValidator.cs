using FluentValidation;

namespace Harv.Edc.Application.Documents;

public sealed class PatchDocumentInputValidator : AbstractValidator<PatchDocumentInput>
{
    public PatchDocumentInputValidator()
    {
        RuleFor(input => input.Id)
            .NotEmpty();

        RuleFor(input => input.DocumentNumber)
            .MaximumLength(450)
            .When(input => input.DocumentNumber is not null);

        RuleFor(input => input.Title)
            .MaximumLength(500)
            .When(input => input.Title is not null);

        RuleFor(input => input.Classification)
            .Must(Harv.Edc.Domain.Documents.DocumentClassifications.IsValid)
            .When(input => input.Classification is not null)
            .WithMessage("Classification must be one of the controlled document types.");

        RuleFor(input => input.Origin)
            .MaximumLength(100)
            .When(input => input.Origin is not null);

        RuleFor(input => input.RetentionDays)
            .GreaterThanOrEqualTo(0)
            .When(input => input.RetentionDays is not null);

        RuleFor(input => input.ProjectId)
            .Must(projectId => projectId != Guid.Empty)
            .When(input => input.ProjectId.HasValue)
            .WithMessage("Project ID must not be empty.");

        RuleFor(input => input.OwnerId)
            .Must(ownerId => ownerId != Guid.Empty)
            .When(input => input.OwnerId.HasValue)
            .WithMessage("Owner ID must not be empty.");
    }
}
