using FluentValidation;

namespace Harv.Edc.Application.Users;

public sealed class UpdateUserInputValidator : AbstractValidator<UpdateUserInput>
{
    public UpdateUserInputValidator()
    {
        RuleFor(input => input.Username).NotEmpty().WithMessage("Username is required.").MaximumLength(100).WithMessage("Username must be at most 100 characters.");
        RuleFor(input => input.Email).NotEmpty().WithMessage("Email is required.").MaximumLength(320).WithMessage("Email must be at most 320 characters.");
        RuleFor(input => input.DisplayName).NotEmpty().WithMessage("Display name is required.").MaximumLength(200).WithMessage("Display name must be at most 200 characters.");
    }
}
