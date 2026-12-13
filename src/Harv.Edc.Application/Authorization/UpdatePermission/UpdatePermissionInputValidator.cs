using FluentValidation;

namespace Harv.Edc.Application.Authorization;

public sealed class UpdatePermissionInputValidator : AbstractValidator<UpdatePermissionInput>
{
    public UpdatePermissionInputValidator()
    {
        RuleFor(input => input.Key).NotEmpty().WithMessage("Permission key is required.").MaximumLength(200).WithMessage("Permission key must be at most 200 characters.");
        RuleFor(input => input.Description).NotEmpty().WithMessage("Permission description is required.").MaximumLength(500).WithMessage("Permission description must be at most 500 characters.");
    }
}
