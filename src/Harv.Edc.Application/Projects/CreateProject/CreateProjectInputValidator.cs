using FluentValidation;

namespace Harv.Edc.Application.Projects;

public sealed class CreateProjectInputValidator : AbstractValidator<CreateProjectInput>
{
    public CreateProjectInputValidator()
    {
        RuleFor(input => input.ProjectNumber).NotEmpty().WithMessage(ProjectInputErrors.ProjectNumberRequired);
        RuleFor(input => input.Name).NotEmpty().WithMessage(ProjectInputErrors.NameRequired);
        RuleFor(input => input.Description).NotEmpty().WithMessage(ProjectInputErrors.DescriptionRequired);
        RuleFor(input => input.OwnerId).Must(ownerId => ownerId != Guid.Empty).WithMessage(ProjectInputErrors.OwnerRequired)
            .When(input => input.OwnerId is not null);
    }
}
