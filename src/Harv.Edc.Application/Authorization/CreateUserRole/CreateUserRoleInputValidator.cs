using FluentValidation;

namespace Harv.Edc.Application.Authorization;

public sealed class CreateUserRoleInputValidator : AbstractValidator<CreateUserRoleInput>
{
    public CreateUserRoleInputValidator()
    {
        RuleFor(input => input.UserId).NotEmpty().WithMessage("User is required.");
        RuleFor(input => input.RoleId).NotEmpty().WithMessage("Role is required.");
    }
}
