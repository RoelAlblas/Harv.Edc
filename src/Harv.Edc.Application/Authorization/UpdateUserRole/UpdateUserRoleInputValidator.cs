using FluentValidation;

namespace Harv.Edc.Application.Authorization;

public sealed class UpdateUserRoleInputValidator : AbstractValidator<UpdateUserRoleInput>
{
    public UpdateUserRoleInputValidator()
    {
        RuleFor(input => input.UserId).NotEmpty().WithMessage("User is required.");
        RuleFor(input => input.RoleId).NotEmpty().WithMessage("Role is required.");
    }
}
