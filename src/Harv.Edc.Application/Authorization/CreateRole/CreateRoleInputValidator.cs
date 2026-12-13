using FluentValidation;

namespace Harv.Edc.Application.Authorization;

public sealed class CreateRoleInputValidator : AbstractValidator<CreateRoleInput>
{
    public CreateRoleInputValidator()
    {
        RuleFor(input => input.Name).NotEmpty().WithMessage("Role name is required.");
        RuleFor(input => input.Description).NotEmpty().WithMessage("Role description is required.");
    }
}
