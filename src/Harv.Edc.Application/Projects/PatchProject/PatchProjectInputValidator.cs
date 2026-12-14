using FluentValidation;

namespace Harv.Edc.Application.Projects;

public sealed class PatchProjectInputValidator : AbstractValidator<PatchProjectInput>
{
    public PatchProjectInputValidator()
    {
        RuleFor(input => input.ProjectNumber).NotEmpty().WithMessage(ProjectInputErrors.ProjectNumberRequired)
            .When(input => input.ProjectNumber is not null);
        RuleFor(input => input.Name).NotEmpty().WithMessage(ProjectInputErrors.NameRequired)
            .When(input => input.Name is not null);
        RuleFor(input => input.Description).NotEmpty().WithMessage(ProjectInputErrors.DescriptionRequired)
            .When(input => input.Description is not null);
        RuleFor(input => input.OwnerId).Must(ownerId => ownerId != Guid.Empty).WithMessage(ProjectInputErrors.OwnerRequired)
            .When(input => input.OwnerId is not null);
        RuleFor(input => input)
            .Must(input => input.ProjectNumber is not null || input.Name is not null || input.Description is not null || input.OwnerId is not null)
            .OverridePropertyName("input")
            .WithMessage("Provide at least one field to update.");
    }
}
