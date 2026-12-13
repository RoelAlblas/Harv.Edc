using FluentValidation;

namespace Harv.Edc.Application.Authorization;

public sealed class UpdateRoleInputValidator : AbstractValidator<UpdateRoleInput>
{
    public UpdateRoleInputValidator()
    {
        RuleFor(input => input.Name).NotEmpty().WithMessage("Role name is required.");
        RuleFor(input => input.Description).NotEmpty().WithMessage("Role description is required.");
    }
}
