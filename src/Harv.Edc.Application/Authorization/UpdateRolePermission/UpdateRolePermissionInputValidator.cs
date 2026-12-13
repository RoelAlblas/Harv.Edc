using FluentValidation;

namespace Harv.Edc.Application.Authorization;

public sealed class UpdateRolePermissionInputValidator : AbstractValidator<UpdateRolePermissionInput>
{
    public UpdateRolePermissionInputValidator()
    {
        RuleFor(input => input.RoleId).NotEmpty().WithMessage("Role is required.");
        RuleFor(input => input.PermissionId).NotEmpty().WithMessage("Permission is required.");
    }
}
